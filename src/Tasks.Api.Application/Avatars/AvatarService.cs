using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Security;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Avatars;

/// <summary>
/// Uploads, deletes, and reads user avatars.
/// </summary>
public sealed class AvatarService
{
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAvatarStorage _storage;
    private readonly IIdenticonGenerator _identicons;
    private readonly IClock _clock;
    private readonly UserAccessService _access;
    private readonly AvatarUploadOptions _uploadOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="AvatarService"/> class.
    /// </summary>
    public AvatarService(
        IUserRepository users,
        IUnitOfWork unitOfWork,
        IAvatarStorage storage,
        IIdenticonGenerator identicons,
        IClock clock,
        UserAccessService access,
        AvatarUploadOptions uploadOptions)
    {
        _users = users;
        _unitOfWork = unitOfWork;
        _storage = storage;
        _identicons = identicons;
        _clock = clock;
        _access = access;
        _uploadOptions = uploadOptions;
    }

    /// <summary>
    /// Replaces the current user's custom avatar.
    /// </summary>
    /// <param name="request"><see cref="UploadAvatarRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the avatar is stored.</returns>
    public async Task UploadMineAsync(UploadAvatarRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = await RequireActorAsync(cancellationToken).ConfigureAwait(false);
        await ReplaceAvatarAsync(actor.Id, request, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Restores the current user's identicon.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the custom avatar is removed.</returns>
    public async Task DeleteMineAsync(CancellationToken cancellationToken)
    {
        var actor = await RequireActorAsync(cancellationToken).ConfigureAwait(false);
        await ClearAvatarAsync(actor.Id, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Replaces a user's avatar. Allowed for the owner or <c>SystemAdmin</c>.
    /// </summary>
    /// <param name="request"><see cref="UploadUserAvatarCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the avatar is stored.</returns>
    public async Task UploadForUserAsync(UploadUserAvatarCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = await RequireActorAsync(cancellationToken).ConfigureAwait(false);
        if (!UserPermissions.CanChangeAvatar(actor, request.UserId))
        {
            throw new ForbiddenAppException();
        }

        await ReplaceAvatarAsync(request.UserId, request.File, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Restores a user's identicon. Allowed for the owner or <c>SystemAdmin</c>.
    /// </summary>
    /// <param name="userId">Target user identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the custom avatar is removed.</returns>
    public async Task DeleteForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var actor = await RequireActorAsync(cancellationToken).ConfigureAwait(false);
        if (!UserPermissions.CanChangeAvatar(actor, userId))
        {
            throw new ForbiddenAppException();
        }

        await ClearAvatarAsync(userId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Returns the custom avatar or a generated identicon.
    /// </summary>
    /// <param name="userId">User identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Avatar bytes and content type.</returns>
    public async Task<AvatarContentResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        await RequireActorAsync(cancellationToken).ConfigureAwait(false);
        var user = await _users.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            throw new NotFoundAppException("User was not found.");
        }

        if (user.IsActive && user.HasCustomAvatar && !string.IsNullOrWhiteSpace(user.AvatarPath))
        {
            var stored = await _storage.OpenReadAsync(user.AvatarPath, cancellationToken).ConfigureAwait(false);
            if (stored is not null)
            {
                return new AvatarContentResponse(stored.Content, stored.ContentType);
            }
        }

        return new AvatarContentResponse(_identicons.GeneratePng(user.Id), AvatarFileRules.PngContentType);
    }

    private async Task<Domain.Entities.User> RequireActorAsync(CancellationToken cancellationToken)
    {
        return await _access.EnsureAccessAsync(
            new HttpRequestPath("GET", "/api/v1/users/avatar"),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task ReplaceAvatarAsync(Guid userId, UploadAvatarRequest request, CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("User was not found.");
        if (!user.IsActive)
        {
            throw new NotFoundAppException("User was not found.");
        }

        var kind = AvatarFileRules.Detect(new AvatarFileCheck(request.Content, _uploadOptions.MaxBytes));
        var path = $"{user.Id:N}{kind.Extension}";
        var previousPath = user.HasCustomAvatar ? user.AvatarPath : null;

        await _storage.SaveAsync(new AvatarSaveRequest(path, request.Content, kind.ContentType), cancellationToken)
            .ConfigureAwait(false);
        user.HasCustomAvatar = true;
        user.AvatarPath = path;
        user.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(previousPath)
            && !string.Equals(previousPath, path, StringComparison.Ordinal))
        {
            await _storage.DeleteAsync(previousPath, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ClearAvatarAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await _users.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("User was not found.");

        var previousPath = user.HasCustomAvatar ? user.AvatarPath : null;
        user.HasCustomAvatar = false;
        user.AvatarPath = null;
        user.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(previousPath))
        {
            await _storage.DeleteAsync(previousPath, cancellationToken).ConfigureAwait(false);
        }
    }
}

/// <summary>
/// Upload avatar for a specific user.
/// </summary>
/// <param name="UserId">Target user identifier.</param>
/// <param name="File"><see cref="UploadAvatarRequest"/>.</param>
public sealed record UploadUserAvatarCommand(Guid UserId, UploadAvatarRequest File);

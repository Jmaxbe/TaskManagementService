using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Users;

/// <summary>
/// System-administrator operations for creating and updating users.
/// </summary>
public sealed class UserAdminService
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IEmailSender _emailSender;
    private readonly IClock _clock;
    private readonly UserAccessService _access;
    private readonly InviteEmailComposer _inviteEmail;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserAdminService"/> class.
    /// </summary>
    public UserAdminService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        IEmailSender emailSender,
        IClock clock,
        UserAccessService access,
        InviteEmailComposer inviteEmail)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _emailSender = emailSender;
        _clock = clock;
        _access = access;
        _inviteEmail = inviteEmail;
    }

    /// <summary>
    /// Creates a user, emails a temporary password, and does not return the password.
    /// </summary>
    /// <param name="request">New user data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created user.</returns>
    public async Task<AdminUserResponse> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _access.EnsureSystemAdminAsync(cancellationToken).ConfigureAwait(false);

        var email = UserInputValidator.RequireEmail(request.Email);
        var lastName = UserInputValidator.RequireName(new NameFieldRequest("lastName", "Last name", request.LastName));
        var firstName = UserInputValidator.RequireName(new NameFieldRequest("firstName", "First name", request.FirstName));
        var middleName = UserInputValidator.OptionalMiddleName(request.MiddleName);

        var existing = await _users.GetByEmailAsync(email, cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            throw new ConflictAppException("A user with this email already exists.");
        }

        var temporaryPassword = TemporaryPasswordGenerator.Generate(email);
        var now = _clock.UtcNow;
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            LastName = lastName,
            FirstName = firstName,
            MiddleName = middleName,
            MustChangePassword = true,
            CanCreateProjects = request.CanCreateProjects,
            IsSystemAdmin = false,
            IsActive = true,
            HasCustomAvatar = false,
            CreatedAt = now,
            UpdatedAt = now,
        };
        user.PasswordHash = _passwordHasher.Hash(new PasswordHashRequest(user, temporaryPassword));

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await _users.AddAsync(user, ct).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                await SendInviteAsync(new InviteEmailRequest(user, temporaryPassword), ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);

        return UserMappings.ToAdminUser(user);
    }

    /// <summary>
    /// Lists all users.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Admin user list.</returns>
    public async Task<IReadOnlyList<AdminUserResponse>> ListAsync(CancellationToken cancellationToken)
    {
        await _access.EnsureSystemAdminAsync(cancellationToken).ConfigureAwait(false);
        var users = await _users.ListAsync(cancellationToken).ConfigureAwait(false);
        return users.Select(UserMappings.ToAdminUser).ToList();
    }

    /// <summary>
    /// Updates email, project-creation flag, or active state.
    /// </summary>
    /// <param name="request">Target user and patch.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated user.</returns>
    public async Task<AdminUserResponse> UpdateAsync(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await _access.EnsureSystemAdminAsync(cancellationToken).ConfigureAwait(false);

        var user = await _users.GetByIdAsync(request.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("User was not found.");

        var patch = request.Patch ?? throw new ValidationAppException("body", "Request body is required.");
        if (patch.CanCreateProjects is null && patch.Email is null && patch.IsActive is null)
        {
            throw new ValidationAppException("body", "At least one of canCreateProjects, email, or isActive is required.");
        }

        if (patch.Email is not null)
        {
            var email = UserInputValidator.RequireEmail(patch.Email);
            var existing = await _users.GetByEmailAsync(email, cancellationToken).ConfigureAwait(false);
            if (existing is not null && existing.Id != user.Id)
            {
                throw new ConflictAppException("A user with this email already exists.");
            }

            user.Email = email;
        }

        if (patch.CanCreateProjects is not null)
        {
            user.CanCreateProjects = patch.CanCreateProjects.Value;
        }

        if (patch.IsActive is not null)
        {
            user.IsActive = patch.IsActive.Value;
            if (!user.IsActive)
            {
                await _refreshTokens.RevokeAllForUserAsync(
                    new RevokeUserTokensRequest(user.Id, _clock.UtcNow),
                    cancellationToken).ConfigureAwait(false);
            }
        }

        user.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return UserMappings.ToAdminUser(user);
    }

    /// <summary>
    /// Issues a new temporary password and emails it. The previous temporary password stops working.
    /// </summary>
    /// <param name="userId">Target user identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the invite is resent.</returns>
    public async Task ResendInviteAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _access.EnsureSystemAdminAsync(cancellationToken).ConfigureAwait(false);
        var user = await _users.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("User was not found.");

        if (!user.IsActive)
        {
            throw new ConflictAppException("Cannot resend an invite to a deactivated user.");
        }

        var temporaryPassword = TemporaryPasswordGenerator.Generate(user.Email);
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                user.PasswordHash = _passwordHasher.Hash(new PasswordHashRequest(user, temporaryPassword));
                user.MustChangePassword = true;
                user.UpdatedAt = _clock.UtcNow;
                await _refreshTokens.RevokeAllForUserAsync(
                    new RevokeUserTokensRequest(user.Id, user.UpdatedAt),
                    ct).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                await SendInviteAsync(new InviteEmailRequest(user, temporaryPassword), ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
    }

    private async Task SendInviteAsync(InviteEmailRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var message = _inviteEmail.Compose(request);
            await _emailSender.SendAsync(message, cancellationToken).ConfigureAwait(false);
        }
        catch (MailDeliveryException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new MailDeliveryException("Failed to send the invitation email.", exception);
        }
    }
}

/// <summary>
/// Admin update command combining the route id and patch body.
/// </summary>
/// <param name="UserId">Target user identifier.</param>
/// <param name="Patch">Patch body.</param>
public sealed record UpdateUserCommand(Guid UserId, UpdateUserRequest Patch);

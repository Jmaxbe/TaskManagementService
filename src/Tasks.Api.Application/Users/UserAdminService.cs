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
    /// <param name="request"><see cref="CreateUserRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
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
            },
            cancellationToken).ConfigureAwait(false);

        try
        {
            await SendInviteAsync(new InviteEmailRequest(user, temporaryPassword), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception)
        {
            await CompensateFailedInviteAsync(user).ConfigureAwait(false);
            throw;
        }

        return UserMappings.ToAdminUser(user);
    }

    /// <summary>
    /// Lists all users.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Admin user list.</returns>
    public async Task<IEnumerable<AdminUserResponse>> ListAsync(CancellationToken cancellationToken)
    {
        await _access.EnsureSystemAdminAsync(cancellationToken).ConfigureAwait(false);
        var users = await _users.ListAsync(cancellationToken).ConfigureAwait(false);
        return users.Select(UserMappings.ToAdminUser).ToList();
    }

    /// <summary>
    /// Returns one user by identifier.
    /// </summary>
    /// <param name="userId">User identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The admin user payload.</returns>
    public async Task<AdminUserResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        await _access.EnsureSystemAdminAsync(cancellationToken).ConfigureAwait(false);
        var user = await _users.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("User was not found.");
        return UserMappings.ToAdminUser(user);
    }

    /// <summary>
    /// Updates email, project-creation flag, or active state.
    /// </summary>
    /// <param name="request"><see cref="UpdateUserCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated user.</returns>
    public async Task<AdminUserResponse> UpdateAsync(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = await _access.EnsureSystemAdminAsync(cancellationToken).ConfigureAwait(false);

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

        var revokeTokens = false;
        if (patch.IsActive is not null)
        {
            if (patch.IsActive.Value)
            {
                user.IsActive = true;
            }
            else
            {
                await EnsureCanDeactivateAsync(new DeactivateUserCheck(actor, user), cancellationToken)
                    .ConfigureAwait(false);
                user.IsActive = false;
                revokeTokens = true;
            }
        }

        user.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                if (revokeTokens)
                {
                    await _refreshTokens.RevokeAllForUserAsync(
                        new RevokeUserTokensRequest(user.Id, user.UpdatedAt),
                        ct).ConfigureAwait(false);
                }

                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
        return UserMappings.ToAdminUser(user);
    }

    /// <summary>
    /// Issues a new temporary password and emails it. The previous temporary password stops working.
    /// </summary>
    /// <param name="userId">Target user identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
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

        var previousHash = user.PasswordHash;
        var previousMustChange = user.MustChangePassword;
        var previousUpdatedAt = user.UpdatedAt;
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
            },
            cancellationToken).ConfigureAwait(false);

        try
        {
            await SendInviteAsync(new InviteEmailRequest(user, temporaryPassword), cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception)
        {
            await RestoreInviteStateAsync(
                new InviteStateRestore(user, previousHash, previousMustChange, previousUpdatedAt))
                .ConfigureAwait(false);
            throw;
        }
    }

    private async Task EnsureCanDeactivateAsync(DeactivateUserCheck check, CancellationToken cancellationToken)
    {
        if (check.Target.Id == check.Actor.Id)
        {
            throw new ConflictAppException("System administrators cannot deactivate their own account.");
        }

        if (check.Target.IsSystemAdmin && check.Target.IsActive)
        {
            var activeAdmins = await _users.CountActiveSystemAdminsAsync(cancellationToken).ConfigureAwait(false);
            if (activeAdmins <= 1)
            {
                throw new ConflictAppException("Cannot deactivate the last active system administrator.");
            }
        }
    }

    private async Task CompensateFailedInviteAsync(User user)
    {
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var stored = await _users.GetByIdAsync(user.Id, ct).ConfigureAwait(false);
                if (stored is null)
                {
                    return;
                }

                _users.Remove(stored);
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            },
            CancellationToken.None).ConfigureAwait(false);
    }

    private async Task RestoreInviteStateAsync(InviteStateRestore restore)
    {
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                restore.User.PasswordHash = restore.PasswordHash;
                restore.User.MustChangePassword = restore.MustChangePassword;
                restore.User.UpdatedAt = restore.UpdatedAt;
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            },
            CancellationToken.None).ConfigureAwait(false);
    }

    private async Task SendInviteAsync(InviteEmailRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var message = _inviteEmail.Compose(request);
            await _emailSender.SendAsync(message, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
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
/// <param name="Patch"><see cref="UpdateUserRequest"/>.</param>
public sealed record UpdateUserCommand(Guid UserId, UpdateUserRequest Patch);

internal sealed record DeactivateUserCheck(User Actor, User Target);

internal sealed record InviteStateRestore(
    User User,
    string PasswordHash,
    bool MustChangePassword,
    DateTimeOffset UpdatedAt);

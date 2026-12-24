using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Security;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Auth;

/// <summary>
/// Loads the authenticated user and enforces activity and password-change gates.
/// </summary>
public sealed class UserAccessService
{
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserAccessService"/> class.
    /// </summary>
    /// <param name="users"><see cref="IUserRepository"/>.</param>
    /// <param name="currentUser"><see cref="ICurrentUser"/>.</param>
    public UserAccessService(IUserRepository users, ICurrentUser currentUser)
    {
        _users = users;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Ensures the caller is an active user and, unless the path is exempt, has changed the password.
    /// </summary>
    /// <param name="request"><see cref="HttpRequestPath"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The authenticated user.</returns>
    public async Task<User> EnsureAccessAsync(HttpRequestPath request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedAppException();
        }

        var user = await _users.GetByIdAsync(_currentUser.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAppException();
        }

        if (user.MustChangePassword && !AuthPathRules.IsAllowedDuringPasswordChange(request))
        {
            throw new PasswordChangeRequiredException();
        }

        return user;
    }

    /// <summary>
    /// Ensures the caller is an active user who has already changed the password.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The authenticated user.</returns>
    public async Task<User> EnsureActiveUserAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedAppException();
        }

        var user = await _users.GetByIdAsync(_currentUser.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAppException();
        }

        if (user.MustChangePassword)
        {
            throw new PasswordChangeRequiredException();
        }

        return user;
    }

    /// <summary>
    /// Ensures the caller is an active system administrator who has changed the password.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The administrator user.</returns>
    public async Task<User> EnsureSystemAdminAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            throw new UnauthorizedAppException();
        }

        var user = await _users.GetByIdAsync(_currentUser.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAppException();
        }

        if (user.MustChangePassword)
        {
            throw new PasswordChangeRequiredException();
        }

        if (!UserPermissions.CanAdministerUsers(user))
        {
            throw new ForbiddenAppException();
        }

        return user;
    }
}

using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Users;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Auth;

/// <summary>
/// Authentication, token rotation, and password change.
/// </summary>
public sealed class AuthService
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenHasher _tokenHasher;
    private readonly ITokenService _tokenService;
    private readonly IClock _clock;
    private readonly ICurrentUser _currentUser;
    private readonly IAvatarUrlBuilder _avatarUrls;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthService"/> class.
    /// </summary>
    public AuthService(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IUnitOfWork unitOfWork,
        IPasswordHasher passwordHasher,
        ITokenHasher tokenHasher,
        ITokenService tokenService,
        IClock clock,
        ICurrentUser currentUser,
        IAvatarUrlBuilder avatarUrls)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _unitOfWork = unitOfWork;
        _passwordHasher = passwordHasher;
        _tokenHasher = tokenHasher;
        _tokenService = tokenService;
        _clock = clock;
        _currentUser = currentUser;
        _avatarUrls = avatarUrls;
    }

    /// <summary>
    /// Authenticates with email and password and issues a token pair.
    /// </summary>
    /// <param name="request"><see cref="LoginRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Access and refresh tokens.</returns>
    public async Task<AuthTokensResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var email = UserInputValidator.RequireEmail(request.Email);
        if (string.IsNullOrEmpty(request.Password))
        {
            throw new ValidationAppException("password", "Password is required.");
        }

        var user = await _users.GetByEmailAsync(email, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        var verified = _passwordHasher.Verify(new PasswordVerifyRequest(user, request.Password));
        if (!verified)
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        var issued = CreateTokenPair(user);
        await _refreshTokens.AddAsync(issued.Refresh, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return issued.Response;
    }

    /// <summary>
    /// Rotates a refresh token and issues a new token pair.
    /// </summary>
    /// <param name="request"><see cref="RefreshRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>New access and refresh tokens.</returns>
    public async Task<AuthTokensResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationAppException("refreshToken", "Refresh token is required.");
        }

        var hash = _tokenHasher.Hash(request.RefreshToken);
        var stored = await _refreshTokens.GetByHashAsync(hash, cancellationToken).ConfigureAwait(false);
        var now = _clock.UtcNow;
        if (stored is null || !stored.IsActive(now) || !stored.User.IsActive)
        {
            throw new UnauthorizedAppException("Refresh token is invalid.");
        }

        AuthTokensResponse? tokens = null;
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var issued = CreateTokenPair(stored.User);
                var revoked = await _refreshTokens.TryRevokeActiveAsync(
                    new RevokeActiveTokenRequest(stored.Id, now, issued.Refresh.Id),
                    ct).ConfigureAwait(false);
                if (!revoked)
                {
                    throw new UnauthorizedAppException("Refresh token is invalid.");
                }

                await _refreshTokens.AddAsync(issued.Refresh, ct).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                tokens = issued.Response;
            },
            cancellationToken).ConfigureAwait(false);

        return tokens ?? throw new UnauthorizedAppException("Refresh token is invalid.");
    }

    /// <summary>
    /// Revokes the supplied refresh token.
    /// </summary>
    /// <param name="request"><see cref="LogoutRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the token is revoked.</returns>
    public async Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationAppException("refreshToken", "Refresh token is required.");
        }

        var hash = _tokenHasher.Hash(request.RefreshToken);
        await _refreshTokens.RevokeByHashIfActiveAsync(
            new RevokeTokenByHashRequest(hash, _clock.UtcNow),
            cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Returns the authenticated user's profile.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Current-user profile.</returns>
    public async Task<CurrentUserResponse> GetMeAsync(CancellationToken cancellationToken)
    {
        var user = await RequireCurrentUserAsync(cancellationToken).ConfigureAwait(false);
        return UserMappings.ToCurrentUser(user, _avatarUrls);
    }

    /// <summary>
    /// Changes the authenticated user's password and clears <c>MustChangePassword</c>.
    /// </summary>
    /// <param name="request"><see cref="ChangePasswordRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the password is updated.</returns>
    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = await RequireCurrentUserAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(request.CurrentPassword))
        {
            throw new ValidationAppException("currentPassword", "Current password is required.");
        }

        if (!_passwordHasher.Verify(new PasswordVerifyRequest(user, request.CurrentPassword)))
        {
            throw new UnauthorizedAppException("Current password is invalid.");
        }

        var errors = PasswordRules.Validate(request.NewPassword, user.Email);
        if (errors.Count > 0)
        {
            throw new ValidationAppException(
                "One or more validation errors occurred.",
                new Dictionary<string, string[]> { ["newPassword"] = errors.ToArray() });
        }

        user.PasswordHash = _passwordHasher.Hash(new PasswordHashRequest(user, request.NewPassword));
        user.MustChangePassword = false;
        user.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await _refreshTokens.RevokeAllForUserAsync(
                    new RevokeUserTokensRequest(user.Id, user.UpdatedAt),
                    ct).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<User> RequireCurrentUserAsync(CancellationToken cancellationToken)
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

        return user;
    }

    private IssuedTokenPair CreateTokenPair(User user)
    {
        var access = _tokenService.CreateAccessToken(user);
        var rawRefresh = _tokenService.CreateRefreshToken();
        var now = _clock.UtcNow;
        var refresh = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = _tokenHasher.Hash(rawRefresh),
            CreatedAt = now,
            ExpiresAt = now.Add(_tokenService.RefreshTokenLifetime),
        };

        return new IssuedTokenPair(
            refresh,
            new AuthTokensResponse(access.Token, rawRefresh, access.ExpiresInSeconds, "Bearer"));
    }

    private sealed record IssuedTokenPair(RefreshToken Refresh, AuthTokensResponse Response);
}

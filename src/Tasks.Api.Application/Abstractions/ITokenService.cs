using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Issues JWT access tokens and opaque refresh tokens.
/// </summary>
public interface ITokenService
{
    /// <summary>
    /// Creates a signed access token for the user.
    /// </summary>
    /// <param name="user"><see cref="User"/>.</param>
    /// <returns>Access token and lifetime in seconds.</returns>
    AccessTokenResult CreateAccessToken(User user);

    /// <summary>
    /// Creates a cryptographically random refresh token.
    /// </summary>
    /// <returns>Raw refresh token.</returns>
    string CreateRefreshToken();

    /// <summary>
    /// Gets the configured refresh-token lifetime.
    /// </summary>
    TimeSpan RefreshTokenLifetime { get; }
}

/// <summary>
/// Issued access token.
/// </summary>
/// <param name="Token">JWT string.</param>
/// <param name="ExpiresInSeconds">Lifetime in seconds.</param>
public sealed record AccessTokenResult(string Token, int ExpiresInSeconds);

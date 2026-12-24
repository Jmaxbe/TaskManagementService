using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Persistence operations for hashed refresh tokens.
/// </summary>
public interface IRefreshTokenRepository
{
    /// <summary>
    /// Loads a refresh token by hash, including the owning user.
    /// </summary>
    /// <param name="tokenHash">SHA-256 hash of the raw token.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The token row, or <see langword="null"/>.</returns>
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a refresh token row.
    /// </summary>
    /// <param name="refreshToken"><see cref="RefreshToken"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the token is tracked.</returns>
    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken);

    /// <summary>
    /// Revokes every active refresh token for a user.
    /// </summary>
    /// <param name="request"><see cref="RevokeUserTokensRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when tokens are marked revoked.</returns>
    Task RevokeAllForUserAsync(RevokeUserTokensRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Revokes a token only when it is still active. Used to make refresh rotation atomic.
    /// </summary>
    /// <param name="request"><see cref="RevokeActiveTokenRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when exactly one active row was revoked.</returns>
    Task<bool> TryRevokeActiveAsync(RevokeActiveTokenRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Revokes a token by hash when it is still active.
    /// </summary>
    /// <param name="request"><see cref="RevokeTokenByHashRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the update finishes.</returns>
    Task RevokeByHashIfActiveAsync(RevokeTokenByHashRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Request to revoke all refresh tokens for a user.
/// </summary>
/// <param name="UserId">User identifier.</param>
/// <param name="RevokedAt">UTC revocation timestamp.</param>
public sealed record RevokeUserTokensRequest(Guid UserId, DateTimeOffset RevokedAt);

/// <summary>
/// Conditional revoke of a single refresh token.
/// </summary>
/// <param name="TokenId">Token row identifier.</param>
/// <param name="RevokedAt">UTC revocation timestamp.</param>
/// <param name="ReplacedByTokenId">Identifier of the replacement token.</param>
public sealed record RevokeActiveTokenRequest(Guid TokenId, DateTimeOffset RevokedAt, Guid ReplacedByTokenId);

/// <summary>
/// Revoke a refresh token by hash.
/// </summary>
/// <param name="TokenHash">SHA-256 hash of the raw token.</param>
/// <param name="RevokedAt">UTC revocation timestamp.</param>
public sealed record RevokeTokenByHashRequest(string TokenHash, DateTimeOffset RevokedAt);

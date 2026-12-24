namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Hashed refresh token issued to a user. The raw token is never stored.
/// </summary>
public sealed class RefreshToken
{
    /// <summary>
    /// Gets or sets the token row identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the owning user identifier.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the SHA-256 hash of the refresh token.
    /// </summary>
    public string TokenHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC expiry timestamp.
    /// </summary>
    public DateTimeOffset ExpiresAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC revocation timestamp, if revoked.
    /// </summary>
    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the token that replaced this one during rotation.
    /// </summary>
    public Guid? ReplacedByTokenId { get; set; }

    /// <summary>
    /// Gets or sets the owning user.
    /// </summary>
    public User User { get; set; } = null!;

    /// <summary>
    /// Gets a value indicating whether the token is revoked.
    /// </summary>
    public bool IsRevoked => RevokedAt is not null;

    /// <summary>
    /// Determines whether the token can still be used at the given UTC instant.
    /// </summary>
    /// <param name="utcNow"><see cref="DateTimeOffset"/>.</param>
    /// <returns><see langword="true"/> when the token is active and unexpired.</returns>
    public bool IsActive(DateTimeOffset utcNow) => !IsRevoked && ExpiresAt > utcNow;
}

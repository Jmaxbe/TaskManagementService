namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Hashes refresh tokens for storage.
/// </summary>
public interface ITokenHasher
{
    /// <summary>
    /// Computes a SHA-256 hash of the raw token.
    /// </summary>
    /// <param name="token">Raw refresh token.</param>
    /// <returns>Hex-encoded hash.</returns>
    string Hash(string token);
}

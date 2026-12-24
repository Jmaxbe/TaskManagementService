using System.Security.Cryptography;
using System.Text;
using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Identity;

/// <summary>
/// SHA-256 hasher for refresh tokens.
/// </summary>
public sealed class Sha256TokenHasher : ITokenHasher
{
    /// <inheritdoc />
    public string Hash(string token)
    {
        ArgumentException.ThrowIfNullOrEmpty(token);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(bytes);
    }
}

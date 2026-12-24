using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Infrastructure.Identity;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for password and refresh-token hashing helpers.
/// </summary>
public sealed class HashingHelperTests
{
    /// <summary>
    /// Password hashes verify the original password and reject others.
    /// </summary>
    [Fact]
    public void IdentityPasswordHasher_HashesAndVerifies()
    {
        var hasher = new IdentityPasswordHasher();
        var user = new User { Id = Guid.NewGuid(), Email = "user@example.com" };
        var hash = hasher.Hash(new PasswordHashRequest(user, "Secret12"));
        user.PasswordHash = hash;

        Assert.False(string.Equals(hash, "Secret12", StringComparison.Ordinal));
        Assert.True(hasher.Verify(new PasswordVerifyRequest(user, "Secret12")));
        Assert.False(hasher.Verify(new PasswordVerifyRequest(user, "Wrong123")));
    }

    /// <summary>
    /// Refresh-token hashes are deterministic and do not equal the raw token.
    /// </summary>
    [Fact]
    public void Sha256TokenHasher_IsDeterministic()
    {
        var hasher = new Sha256TokenHasher();
        const string token = "refresh-token-value";
        var first = hasher.Hash(token);
        var second = hasher.Hash(token);

        Assert.Equal(first, second);
        Assert.NotEqual(token, first);
        Assert.Equal(64, first.Length);
        Assert.NotEqual(first, hasher.Hash("other-token"));
    }
}

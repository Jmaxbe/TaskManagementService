using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Hashes and verifies passwords with ASP.NET Identity.
/// </summary>
public interface IPasswordHasher
{
    /// <summary>
    /// Hashes a password for the given user.
    /// </summary>
    /// <param name="request"><see cref="PasswordHashRequest"/>.</param>
    /// <returns>Password hash.</returns>
    string Hash(PasswordHashRequest request);

    /// <summary>
    /// Verifies a password against a stored hash.
    /// </summary>
    /// <param name="request"><see cref="PasswordVerifyRequest"/>.</param>
    /// <returns><see langword="true"/> when the password matches.</returns>
    bool Verify(PasswordVerifyRequest request);
}

/// <summary>
/// Request to hash a password.
/// </summary>
/// <param name="User"><see cref="User"/>.</param>
/// <param name="Password">Plain password.</param>
public sealed record PasswordHashRequest(User User, string Password);

/// <summary>
/// Request to verify a password.
/// </summary>
/// <param name="User"><see cref="User"/>.</param>
/// <param name="Password">Plain password.</param>
public sealed record PasswordVerifyRequest(User User, string Password);

using Microsoft.AspNetCore.Identity;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Identity;

/// <summary>
/// ASP.NET Identity password hasher adapter.
/// </summary>
public sealed class IdentityPasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    /// <inheritdoc />
    public string Hash(PasswordHashRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.User);
        ArgumentException.ThrowIfNullOrEmpty(request.Password);
        return _hasher.HashPassword(request.User, request.Password);
    }

    /// <inheritdoc />
    public bool Verify(PasswordVerifyRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.User);
        if (string.IsNullOrEmpty(request.Password) || string.IsNullOrEmpty(request.User.PasswordHash))
        {
            return false;
        }

        var result = _hasher.VerifyHashedPassword(request.User, request.User.PasswordHash, request.Password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}

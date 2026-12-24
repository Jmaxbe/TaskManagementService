namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Application user. Accounts are created by <c>SystemAdmin</c>; there is no public registration.
/// </summary>
public sealed class User
{
    /// <summary>
    /// Gets or sets the user identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the unique login email.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the last name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the first name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional middle name.
    /// </summary>
    public string? MiddleName { get; set; }

    /// <summary>
    /// Gets or sets the ASP.NET Identity password hash.
    /// </summary>
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the user must change the password before using other APIs.
    /// </summary>
    public bool MustChangePassword { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user may create projects.
    /// </summary>
    public bool CanCreateProjects { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is a system administrator.
    /// </summary>
    public bool IsSystemAdmin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the account is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a custom avatar file is stored.
    /// </summary>
    public bool HasCustomAvatar { get; set; }

    /// <summary>
    /// Gets or sets the storage path of the custom avatar, if any.
    /// </summary>
    public string? AvatarPath { get; set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC last-update timestamp.
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Gets refresh tokens issued to this user.
    /// </summary>
    public ICollection<RefreshToken> RefreshTokens { get; } = new List<RefreshToken>();
}

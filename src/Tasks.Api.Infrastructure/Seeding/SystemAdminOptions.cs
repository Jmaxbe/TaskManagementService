namespace Tasks.Api.Infrastructure.Seeding;

/// <summary>
/// System administrator seed configuration. Bound from <c>SystemAdmin</c> / environment variables.
/// </summary>
public sealed class SystemAdminOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "SystemAdmin";

    /// <summary>
    /// Gets or sets the administrator email.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the administrator password.
    /// </summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the administrator last name.
    /// </summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the administrator first name.
    /// </summary>
    public string FirstName { get; set; } = string.Empty;
}

namespace Tasks.Api.Infrastructure.Seeding;

/// <summary>
/// Optional demo dataset. Bound from <c>DemoSeed</c>.
/// </summary>
public sealed class DemoSeedOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "DemoSeed";

    /// <summary>
    /// Gets or sets a value indicating whether demo rows are inserted when missing.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the password assigned to demo users.
    /// </summary>
    public string Password { get; set; } = "Demo1234";
}

namespace Tasks.Listener.Consumer.Infrastructure.Identity;

/// <summary>
/// JWT validation configuration for user tokens.
/// </summary>
public sealed class JwtOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Jwt";

    /// <summary>
    /// Gets or sets the token issuer.
    /// </summary>
    public string Issuer { get; set; } = "Tasks.Api";

    /// <summary>
    /// Gets or sets the user token audience.
    /// </summary>
    public string UserAudience { get; set; } = "Tasks.Api";

    /// <summary>
    /// Gets or sets the HMAC signing key shared with Tasks.Api.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;
}

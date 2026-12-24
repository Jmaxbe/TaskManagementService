namespace Tasks.Listener.Http.Infrastructure.Identity;

/// <summary>
/// JWT validation configuration for user and service tokens.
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
    /// Gets or sets the service token audience for ingest.
    /// </summary>
    public string ServiceAudience { get; set; } = "tasks-listener";

    /// <summary>
    /// Gets or sets the HMAC signing key shared with Tasks.Api.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;
}

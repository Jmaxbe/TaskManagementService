namespace Tasks.Api.Infrastructure.Mail;

/// <summary>
/// SMTP configuration. Local defaults target Mailpit.
/// </summary>
public sealed class SmtpOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Smtp";

    /// <summary>
    /// Gets or sets the SMTP host.
    /// </summary>
    public string Host { get; set; } = "localhost";

    /// <summary>
    /// Gets or sets the SMTP port.
    /// </summary>
    public int Port { get; set; } = 1025;

    /// <summary>
    /// Gets or sets a value indicating whether to use SSL/TLS.
    /// </summary>
    public bool UseSsl { get; set; }

    /// <summary>
    /// Gets or sets the optional SMTP user name.
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Gets or sets the optional SMTP password.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Gets or sets the From address.
    /// </summary>
    public string From { get; set; } = "noreply@taskmanagement.local";
}

using Serilog.Core;
using Serilog.Events;

namespace Tasks.Listener.Consumer.Auth;

/// <summary>
/// Masks password, refresh token, and Authorization values in log events.
/// </summary>
public sealed class SecretMaskingEnricher : ILogEventEnricher
{
    private static readonly HashSet<string> SecretProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Password",
        "RefreshToken",
        "AccessToken",
        "Authorization",
        "SigningKey",
        "SecretKey",
    };

    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(propertyFactory);
        foreach (var name in logEvent.Properties.Keys.ToList())
        {
            if (SecretProperties.Contains(name) || name.Contains("Password", StringComparison.OrdinalIgnoreCase))
            {
                logEvent.AddOrUpdateProperty(propertyFactory.CreateProperty(name, "***"));
            }
        }
    }
}

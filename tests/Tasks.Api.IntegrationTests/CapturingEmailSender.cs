using System.Collections.Concurrent;
using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// In-memory email sender used by integration tests.
/// </summary>
public sealed class CapturingEmailSender : IEmailSender
{
    private readonly ConcurrentDictionary<string, EmailMessage> _lastByRecipient = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets or sets a value indicating whether send operations fail.
    /// </summary>
    public bool Fail { get; set; }

    /// <inheritdoc />
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();
        if (Fail)
        {
            throw new InvalidOperationException("SMTP is unavailable.");
        }

        _lastByRecipient[message.To] = message;
        return Task.CompletedTask;
    }

    /// <summary>
    /// Gets the last message sent to the recipient.
    /// </summary>
    /// <param name="email">Recipient email.</param>
    /// <returns>The captured message.</returns>
    public EmailMessage GetLast(string email)
    {
        if (!_lastByRecipient.TryGetValue(email, out var message))
        {
            throw new InvalidOperationException($"No email was captured for {email}.");
        }

        return message;
    }

    /// <summary>
    /// Extracts the temporary password from an invitation email.
    /// </summary>
    /// <param name="email">Recipient email.</param>
    /// <returns>Temporary password.</returns>
    public string GetTemporaryPassword(string email)
    {
        var body = GetLast(email).Body;
        const string marker = "Temporary password: ";
        var start = body.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException("Invitation email did not contain a temporary password.");
        }

        start += marker.Length;
        var end = body.IndexOfAny(['\r', '\n'], start);
        return (end < 0 ? body[start..] : body[start..end]).Trim();
    }
}

namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// SMTP delivery failed. Maps to HTTP 503.
/// </summary>
public sealed class MailDeliveryException : AppException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MailDeliveryException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    /// <param name="innerException"><see cref="Exception"/>.</param>
    public MailDeliveryException(string message, Exception? innerException = null)
        : base(503, "mail_unavailable", message, innerException)
    {
    }
}

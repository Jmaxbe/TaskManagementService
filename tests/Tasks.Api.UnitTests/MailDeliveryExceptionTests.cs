using Tasks.Api.Application.Exceptions;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for mail delivery exception wrapping.
/// </summary>
public sealed class MailDeliveryExceptionTests
{
    /// <summary>
    /// Preserves the underlying SMTP exception.
    /// </summary>
    [Fact]
    public void Constructor_PreservesInnerException()
    {
        var inner = new InvalidOperationException("SMTP down");
        var exception = new MailDeliveryException("Failed to send the invitation email.", inner);

        Assert.Same(inner, exception.InnerException);
        Assert.Equal(503, exception.StatusCode);
        Assert.Equal("mail_unavailable", exception.Code);
    }
}

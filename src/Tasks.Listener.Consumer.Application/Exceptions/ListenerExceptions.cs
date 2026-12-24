namespace Tasks.Listener.Consumer.Application.Exceptions;

/// <summary>
/// Application error mapped to an HTTP ProblemDetails response.
/// </summary>
public abstract class ListenerException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ListenerException"/> class.
    /// </summary>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="code">Stable error code.</param>
    /// <param name="message">Human-readable message.</param>
    protected ListenerException(int statusCode, string code, string message)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
    }

    /// <summary>
    /// Gets the HTTP status code.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    /// Gets the stable error code.
    /// </summary>
    public string Code { get; }
}

/// <summary>
/// Requested resource does not exist or is not visible.
/// </summary>
public sealed class NotFoundListenerException : ListenerException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotFoundListenerException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    public NotFoundListenerException(string message = "The requested resource was not found.")
        : base(404, "not_found", message)
    {
    }
}

/// <summary>
/// Request body is invalid.
/// </summary>
public sealed class ValidationListenerException : ListenerException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationListenerException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    public ValidationListenerException(string message)
        : base(400, "validation_error", message)
    {
    }
}

/// <summary>
/// Tasks.Api rejected the caller as unauthenticated.
/// </summary>
public sealed class UnauthorizedListenerException : ListenerException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnauthorizedListenerException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    public UnauthorizedListenerException(string message = "Authentication is required.")
        : base(401, "unauthorized", message)
    {
    }
}

/// <summary>
/// Tasks.Api rejected the caller as forbidden.
/// </summary>
public sealed class ForbiddenListenerException : ListenerException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ForbiddenListenerException"/> class.
    /// </summary>
    /// <param name="code">Stable error code from Tasks.Api.</param>
    /// <param name="message">Error message.</param>
    public ForbiddenListenerException(string code, string message)
        : base(403, string.IsNullOrWhiteSpace(code) ? "forbidden" : code, message)
    {
    }
}

/// <summary>
/// Tasks.Api is unavailable or returned a server error.
/// </summary>
public sealed class UpstreamListenerException : ListenerException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpstreamListenerException"/> class.
    /// </summary>
    /// <param name="statusCode">HTTP status code, 502 or 503.</param>
    /// <param name="message">Error message.</param>
    public UpstreamListenerException(int statusCode, string message)
        : base(statusCode, statusCode == 503 ? "upstream_unavailable" : "upstream_error", message)
    {
    }
}

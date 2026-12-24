namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// Application error mapped to an HTTP ProblemDetails response.
/// </summary>
public abstract class AppException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppException"/> class.
    /// </summary>
    /// <param name="statusCode">HTTP status code.</param>
    /// <param name="code">Stable machine-readable error code.</param>
    /// <param name="message">Human-readable message.</param>
    /// <param name="innerException">Optional underlying exception.</param>
    protected AppException(int statusCode, string code, string message, Exception? innerException = null)
        : base(message, innerException)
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

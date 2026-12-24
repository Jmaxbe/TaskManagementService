namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// Requested resource does not exist or is not visible. Maps to HTTP 404.
/// </summary>
public sealed class NotFoundAppException : AppException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="NotFoundAppException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    public NotFoundAppException(string message = "The requested resource was not found.")
        : base(404, "not_found", message)
    {
    }
}

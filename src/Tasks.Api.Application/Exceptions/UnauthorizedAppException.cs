namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// Authentication failed. Maps to HTTP 401.
/// </summary>
public sealed class UnauthorizedAppException : AppException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnauthorizedAppException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    public UnauthorizedAppException(string message = "Authentication is required.")
        : base(401, "unauthorized", message)
    {
    }
}

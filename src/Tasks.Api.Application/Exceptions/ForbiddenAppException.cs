namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// Authenticated caller is not allowed to perform the action. Maps to HTTP 403.
/// </summary>
public class ForbiddenAppException : AppException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ForbiddenAppException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    /// <param name="code">Stable error code.</param>
    public ForbiddenAppException(string message = "You do not have permission to perform this action.", string code = "forbidden")
        : base(403, code, message)
    {
    }
}

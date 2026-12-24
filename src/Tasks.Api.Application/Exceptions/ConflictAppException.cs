namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// Request conflicts with current state. Maps to HTTP 409.
/// </summary>
public sealed class ConflictAppException : AppException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConflictAppException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    public ConflictAppException(string message)
        : base(409, "conflict", message)
    {
    }
}

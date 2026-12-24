namespace Tasks.Api.Domain.Exceptions;

/// <summary>
/// Base type for domain rule violations.
/// </summary>
public abstract class DomainException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DomainException"/> class.
    /// </summary>
    /// <param name="message">Error message.</param>
    protected DomainException(string message)
        : base(message)
    {
    }
}

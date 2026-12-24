namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// Invalid request body or query. Maps to HTTP 400.
/// </summary>
public sealed class ValidationAppException : AppException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationAppException"/> class.
    /// </summary>
    /// <param name="message">Summary message.</param>
    /// <param name="errors">Field errors keyed by field name.</param>
    public ValidationAppException(string message, IReadOnlyDictionary<string, string[]> errors)
        : base(400, "validation_error", message)
    {
        Errors = errors;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidationAppException"/> class with a single field error.
    /// </summary>
    /// <param name="field">Field name.</param>
    /// <param name="error">Error message.</param>
    public ValidationAppException(string field, string error)
        : this("One or more validation errors occurred.", new Dictionary<string, string[]> { [field] = [error] })
    {
    }

    /// <summary>
    /// Gets field-level errors.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

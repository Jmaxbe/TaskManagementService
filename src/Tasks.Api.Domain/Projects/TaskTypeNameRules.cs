namespace Tasks.Api.Domain.Projects;

/// <summary>
/// Validation helpers for task type names and descriptions.
/// </summary>
public static class TaskTypeNameRules
{
    /// <summary>
    /// Maximum type name length.
    /// </summary>
    public const int MaxNameLength = 200;

    /// <summary>
    /// Maximum type description length.
    /// </summary>
    public const int MaxDescriptionLength = 4000;

    /// <summary>
    /// Maximum status name length.
    /// </summary>
    public const int MaxStatusNameLength = 100;

    /// <summary>
    /// Default type created with every project.
    /// </summary>
    public const string DefaultTypeName = "Task";

    /// <summary>
    /// Trims and validates a type name.
    /// </summary>
    /// <param name="name">Raw name.</param>
    /// <returns>Trimmed name.</returns>
    public static string RequireName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Type name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > MaxNameLength)
        {
            throw new ArgumentException($"Type name must be at most {MaxNameLength} characters.", nameof(name));
        }

        return trimmed;
    }

    /// <summary>
    /// Builds the case-insensitive uniqueness key for a type name.
    /// </summary>
    /// <param name="name">Trimmed type name.</param>
    /// <returns>Lower-invariant name.</returns>
    public static string Normalize(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return name.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Trims an optional description.
    /// </summary>
    /// <param name="description">Raw description.</param>
    /// <returns>Trimmed description, or <see langword="null"/>.</returns>
    public static string? OptionalDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        var trimmed = description.Trim();
        if (trimmed.Length > MaxDescriptionLength)
        {
            throw new ArgumentException(
                $"Type description must be at most {MaxDescriptionLength} characters.",
                nameof(description));
        }

        return trimmed;
    }

    /// <summary>
    /// Trims and validates a status name.
    /// </summary>
    /// <param name="name">Raw status name.</param>
    /// <returns>Trimmed status name.</returns>
    public static string RequireStatusName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Status name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > MaxStatusNameLength)
        {
            throw new ArgumentException($"Status name must be at most {MaxStatusNameLength} characters.", nameof(name));
        }

        return trimmed;
    }
}

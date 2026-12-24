namespace Tasks.Api.Domain.Tasks;

/// <summary>
/// Validation helpers for task titles, descriptions, and comments.
/// </summary>
public static class TaskFieldRules
{
    /// <summary>
    /// Minimum title length after trimming.
    /// </summary>
    public const int MinTitleLength = 1;

    /// <summary>
    /// Maximum title length.
    /// </summary>
    public const int MaxTitleLength = 200;

    /// <summary>
    /// Maximum description length.
    /// </summary>
    public const int MaxDescriptionLength = 4000;

    /// <summary>
    /// Minimum comment length after trimming.
    /// </summary>
    public const int MinCommentLength = 1;

    /// <summary>
    /// Maximum comment length.
    /// </summary>
    public const int MaxCommentLength = 4000;

    /// <summary>
    /// Trims and validates a task title.
    /// </summary>
    /// <param name="title">Raw title.</param>
    /// <returns>Trimmed title.</returns>
    public static string RequireTitle(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        var trimmed = title.Trim();
        if (trimmed.Length < MinTitleLength || trimmed.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Title must be {MinTitleLength}..{MaxTitleLength} characters.", nameof(title));
        }

        return trimmed;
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
                $"Description must be at most {MaxDescriptionLength} characters.",
                nameof(description));
        }

        return trimmed;
    }

    /// <summary>
    /// Trims and validates a comment body.
    /// </summary>
    /// <param name="body">Raw body.</param>
    /// <returns>Trimmed body.</returns>
    public static string RequireCommentBody(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            throw new ArgumentException("Comment body is required.", nameof(body));
        }

        var trimmed = body.Trim();
        if (trimmed.Length < MinCommentLength || trimmed.Length > MaxCommentLength)
        {
            throw new ArgumentException(
                $"Comment must be {MinCommentLength}..{MaxCommentLength} characters.",
                nameof(body));
        }

        return trimmed;
    }
}

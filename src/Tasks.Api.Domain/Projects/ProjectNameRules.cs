namespace Tasks.Api.Domain.Projects;

/// <summary>
/// Validation and uniqueness helpers for project names.
/// </summary>
public static class ProjectNameRules
{
    /// <summary>
    /// Minimum project name length after trimming.
    /// </summary>
    public const int MinLength = 1;

    /// <summary>
    /// Maximum project name length after trimming.
    /// </summary>
    public const int MaxLength = 200;

    /// <summary>
    /// Trims a project name and checks length bounds.
    /// </summary>
    /// <param name="name">Raw name.</param>
    /// <returns>The trimmed name.</returns>
    /// <exception cref="ArgumentException">Thrown when the name is missing or outside 1..200 characters.</exception>
    public static string RequireValid(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Project name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length < MinLength || trimmed.Length > MaxLength)
        {
            throw new ArgumentException($"Project name must be between {MinLength} and {MaxLength} characters.", nameof(name));
        }

        return trimmed;
    }

    /// <summary>
    /// Builds the case-insensitive uniqueness key.
    /// </summary>
    /// <param name="name">Trimmed project name.</param>
    /// <returns>Lower-invariant name.</returns>
    public static string Normalize(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return name.Trim().ToLowerInvariant();
    }

    /// <summary>
    /// Determines whether two names collide case-insensitively.
    /// </summary>
    /// <param name="left">First name.</param>
    /// <param name="right">Second name.</param>
    /// <returns><see langword="true"/> when the normalized names are equal.</returns>
    public static bool EqualsNormalized(string left, string right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return string.Equals(Normalize(left), Normalize(right), StringComparison.Ordinal);
    }

    /// <summary>
    /// Determines whether a candidate name is already used by a live project.
    /// </summary>
    /// <param name="liveNormalizedNames">Normalized names of live projects.</param>
    /// <param name="candidateName">Candidate display name.</param>
    /// <returns><see langword="true"/> when the candidate collides with a live name.</returns>
    public static bool IsTakenByLiveProject(IEnumerable<string> liveNormalizedNames, string candidateName)
    {
        ArgumentNullException.ThrowIfNull(liveNormalizedNames);
        var normalized = Normalize(RequireValid(candidateName));
        return liveNormalizedNames.Any(existing => string.Equals(existing, normalized, StringComparison.Ordinal));
    }
}

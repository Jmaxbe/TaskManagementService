namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Visibility batch limits.
/// </summary>
public static class TaskVisibilityRules
{
    /// <summary>
    /// Maximum task identifiers in one visibility batch.
    /// </summary>
    public const int MaxBatchSize = 100;
}

/// <summary>
/// Request to resolve which task identifiers the caller may currently access.
/// </summary>
/// <param name="TaskIds"><see cref="Guid"/>.</param>
public sealed record TaskVisibilityRequest(IEnumerable<Guid> TaskIds);

/// <summary>
/// Task identifiers the caller may currently access.
/// </summary>
/// <param name="VisibleTaskIds"><see cref="Guid"/>.</param>
public sealed record TaskVisibilityResponse(IEnumerable<Guid> VisibleTaskIds);

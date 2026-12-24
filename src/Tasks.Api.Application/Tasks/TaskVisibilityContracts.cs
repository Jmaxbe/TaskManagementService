using BuildingBlocks.Contracts;

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Visibility batch limits.
/// </summary>
public static class TaskVisibilityRules
{
    /// <summary>
    /// Maximum task identifiers in one visibility batch.
    /// </summary>
    public const int MaxBatchSize = TaskVisibilityLimits.MaxBatchSize;
}

/// <summary>
/// Request to resolve which task identifiers the caller may currently access.
/// </summary>
/// <param name="TaskIds">Task identifiers to check.</param>
public sealed record TaskVisibilityRequest(IEnumerable<Guid> TaskIds);

/// <summary>
/// Task identifiers the caller may currently access.
/// </summary>
/// <param name="VisibleTaskIds">Visible task identifiers.</param>
public sealed record TaskVisibilityResponse(IEnumerable<Guid> VisibleTaskIds);

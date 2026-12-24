namespace BuildingBlocks.Contracts;

/// <summary>
/// Shared visibility batch limits for Tasks.Api and both listeners.
/// </summary>
public static class TaskVisibilityLimits
{
    /// <summary>
    /// Maximum task identifiers in one visibility batch.
    /// </summary>
    public const int MaxBatchSize = 100;
}

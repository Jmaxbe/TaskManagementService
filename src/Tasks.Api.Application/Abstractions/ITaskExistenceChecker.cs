namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Checks whether any task row, including soft-deleted tasks, still references a type or status.
/// </summary>
public interface ITaskExistenceChecker
{
    /// <summary>
    /// Determines whether any task references the type.
    /// </summary>
    /// <param name="typeId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when any task row references the type.</returns>
    Task<bool> HasLiveTasksForTypeAsync(Guid typeId, CancellationToken cancellationToken);

    /// <summary>
    /// Determines whether any task references the status.
    /// </summary>
    /// <param name="query"><see cref="TaskStatusUsageQuery"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when any task row references the status.</returns>
    Task<bool> HasLiveTasksForStatusAsync(TaskStatusUsageQuery query, CancellationToken cancellationToken);
}

/// <summary>
/// Type and status identifiers used for live-task checks.
/// </summary>
/// <param name="TypeId"><see cref="Guid"/>.</param>
/// <param name="StatusId"><see cref="Guid"/>.</param>
public sealed record TaskStatusUsageQuery(Guid TypeId, Guid StatusId);

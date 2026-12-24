namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Checks whether live tasks still reference a type or status.
/// </summary>
public interface ITaskExistenceChecker
{
    /// <summary>
    /// Determines whether the type has live tasks.
    /// </summary>
    /// <param name="typeId">Type identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/> when live tasks exist.</returns>
    Task<bool> HasLiveTasksForTypeAsync(Guid typeId, CancellationToken cancellationToken);

    /// <summary>
    /// Determines whether the status has live tasks.
    /// </summary>
    /// <param name="query">Type and status identifiers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns><see langword="true"/> when live tasks exist.</returns>
    Task<bool> HasLiveTasksForStatusAsync(TaskStatusUsageQuery query, CancellationToken cancellationToken);
}

/// <summary>
/// Type and status identifiers used for live-task checks.
/// </summary>
/// <param name="TypeId">Type identifier.</param>
/// <param name="StatusId">Status identifier.</param>
public sealed record TaskStatusUsageQuery(Guid TypeId, Guid StatusId);

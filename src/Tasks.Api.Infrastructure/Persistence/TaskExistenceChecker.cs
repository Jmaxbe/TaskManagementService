using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// Live-task checker used until the tasks slice exists. Always reports no live tasks.
/// </summary>
public sealed class TaskExistenceChecker : ITaskExistenceChecker
{
    /// <inheritdoc />
    public Task<bool> HasLiveTasksForTypeAsync(Guid typeId, CancellationToken cancellationToken)
    {
        _ = typeId;
        _ = cancellationToken;
        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task<bool> HasLiveTasksForStatusAsync(TaskStatusUsageQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        _ = cancellationToken;
        return Task.FromResult(false);
    }
}

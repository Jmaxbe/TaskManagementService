using Microsoft.EntityFrameworkCore;
using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// Live-task checker backed by persisted tasks.
/// </summary>
public sealed class TaskExistenceChecker : ITaskExistenceChecker
{
    private readonly TasksDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskExistenceChecker"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    public TaskExistenceChecker(TasksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<bool> HasLiveTasksForTypeAsync(Guid typeId, CancellationToken cancellationToken)
    {
        return _dbContext.Tasks.AnyAsync(task => task.TypeId == typeId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> HasLiveTasksForStatusAsync(TaskStatusUsageQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return _dbContext.Tasks.AnyAsync(
            task => task.TypeId == query.TypeId && task.StatusId == query.StatusId,
            cancellationToken);
    }
}

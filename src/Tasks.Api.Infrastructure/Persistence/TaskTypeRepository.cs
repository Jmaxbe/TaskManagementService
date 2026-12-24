using Microsoft.EntityFrameworkCore;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="ITaskTypeRepository"/>.
/// </summary>
public sealed class TaskTypeRepository : ITaskTypeRepository
{
    private readonly TasksDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskTypeRepository"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    public TaskTypeRepository(TasksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<TaskType?> GetByIdAsync(TaskTypeKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        return QueryWithWorkflow()
            .FirstOrDefaultAsync(
                type => type.ProjectId == key.ProjectId && type.Id == key.TypeId,
                cancellationToken);
    }

    /// <inheritdoc />
    public Task<TaskType?> GetByTypeIdAsync(Guid typeId, CancellationToken cancellationToken)
    {
        return QueryWithWorkflow()
            .FirstOrDefaultAsync(type => type.Id == typeId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TaskType?> GetByNormalizedNameAsync(TaskTypeNameQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        return _dbContext.TaskTypes.FirstOrDefaultAsync(
            type => type.ProjectId == query.ProjectId && type.NameNormalized == query.NameNormalized,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskType>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return await QueryWithWorkflow()
            .AsNoTracking()
            .Where(type => type.ProjectId == projectId)
            .OrderBy(type => type.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskType>> ListByIdsAsync(
        IReadOnlyCollection<Guid> typeIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(typeIds);
        if (typeIds.Count == 0)
        {
            return [];
        }

        return await QueryWithWorkflow()
            .AsNoTracking()
            .Where(type => typeIds.Contains(type.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddAsync(TaskType taskType, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(taskType);
        await _dbContext.TaskTypes.AddAsync(taskType, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Remove(TaskType taskType)
    {
        ArgumentNullException.ThrowIfNull(taskType);
        _dbContext.TaskTypes.Remove(taskType);
    }

    /// <inheritdoc />
    public async Task AddStatusAsync(TaskTypeStatus status, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(status);
        await _dbContext.TaskTypeStatuses.AddAsync(status, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void RemoveStatus(TaskTypeStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        _dbContext.TaskTypeStatuses.Remove(status);
    }

    /// <inheritdoc />
    public async Task AddTransitionAsync(TaskTypeTransition transition, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transition);
        await _dbContext.TaskTypeTransitions.AddAsync(transition, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void RemoveTransitions(IEnumerable<TaskTypeTransition> transitions)
    {
        ArgumentNullException.ThrowIfNull(transitions);
        _dbContext.TaskTypeTransitions.RemoveRange(transitions);
    }

    private IQueryable<TaskType> QueryWithWorkflow()
    {
        return _dbContext.TaskTypes
            .Include(type => type.Statuses)
            .Include(type => type.Transitions);
    }
}

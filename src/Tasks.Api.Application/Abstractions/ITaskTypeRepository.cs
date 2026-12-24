using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Persistence operations for project task types, statuses, and transitions.
/// </summary>
public interface ITaskTypeRepository
{
    /// <summary>
    /// Loads a type in a project, including statuses and transitions.
    /// </summary>
    /// <param name="key"><see cref="TaskTypeKey"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    Task<TaskType?> GetByIdAsync(TaskTypeKey key, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a type by identifier, including statuses and transitions.
    /// </summary>
    /// <param name="typeId">Type identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    Task<TaskType?> GetByTypeIdAsync(Guid typeId, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a type by case-insensitive name within a project.
    /// </summary>
    /// <param name="query"><see cref="TaskTypeNameQuery"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The type, or <see langword="null"/>.</returns>
    Task<TaskType?> GetByNormalizedNameAsync(TaskTypeNameQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Lists types of a project, including statuses and transitions.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Types ordered by name.</returns>
    Task<IReadOnlyList<TaskType>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>
    /// Loads types by identifier, including statuses and transitions.
    /// </summary>
    /// <param name="typeIds">Task type identifiers.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Matching types.</returns>
    Task<IReadOnlyList<TaskType>> ListByIdsAsync(IReadOnlyCollection<Guid> typeIds, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a type with its statuses and transitions.
    /// </summary>
    /// <param name="taskType"><see cref="TaskType"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the type is tracked.</returns>
    Task AddAsync(TaskType taskType, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a type. Statuses and transitions cascade.
    /// </summary>
    /// <param name="taskType"><see cref="TaskType"/>.</param>
    void Remove(TaskType taskType);

    /// <summary>
    /// Adds a status.
    /// </summary>
    /// <param name="status"><see cref="TaskTypeStatus"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the status is tracked.</returns>
    Task AddStatusAsync(TaskTypeStatus status, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a status.
    /// </summary>
    /// <param name="status"><see cref="TaskTypeStatus"/>.</param>
    void RemoveStatus(TaskTypeStatus status);

    /// <summary>
    /// Adds a transition.
    /// </summary>
    /// <param name="transition"><see cref="TaskTypeTransition"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the transition is tracked.</returns>
    Task AddTransitionAsync(TaskTypeTransition transition, CancellationToken cancellationToken);

    /// <summary>
    /// Removes transitions.
    /// </summary>
    /// <param name="transitions"><see cref="TaskTypeTransition"/>.</param>
    void RemoveTransitions(IEnumerable<TaskTypeTransition> transitions);
}

/// <summary>
/// Project and type identifiers.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="TypeId">Type identifier.</param>
public sealed record TaskTypeKey(Guid ProjectId, Guid TypeId);

/// <summary>
/// Project and normalized type name.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="NameNormalized">Normalized type name.</param>
public sealed record TaskTypeNameQuery(Guid ProjectId, string NameNormalized);

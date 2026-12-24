using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Persistence operations for tasks and task people.
/// </summary>
public interface ITaskRepository
{
    /// <summary>
    /// Loads a task by identifier, including people. Soft-deleted rows are included.
    /// </summary>
    /// <param name="id">Task identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The task, or <see langword="null"/>.</returns>
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Loads tasks by identifier, including people. Soft-deleted rows are included.
    /// </summary>
    /// <param name="ids">Task identifiers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Matching tasks.</returns>
    Task<IReadOnlyList<TaskItem>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a task with coauthors and watchers.
    /// </summary>
    /// <param name="task">Task to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the task is tracked.</returns>
    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces coauthors of a task.
    /// </summary>
    /// <param name="change">Task and replacement coauthors.</param>
    void ReplaceCoAuthors(TaskPeopleReplace change);

    /// <summary>
    /// Replaces watchers of a task.
    /// </summary>
    /// <param name="change">Task and replacement watchers.</param>
    void ReplaceWatchers(TaskPeopleReplace change);

    /// <summary>
    /// Lists live tasks visible to the caller, with filters, sort, and pagination.
    /// </summary>
    /// <param name="query">List query.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Page of tasks and total count.</returns>
    Task<TaskListPage> ListAsync(TaskListQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Lists group keys and counts for a grouped task list.
    /// </summary>
    /// <param name="query">List query including group-by.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Groups with a page of items.</returns>
    Task<IReadOnlyList<TaskListGroup>> ListGroupedAsync(TaskListQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Clears a user from assignee, coauthor, and watcher on every task in the project, including soft-deleted tasks.
    /// </summary>
    /// <param name="key">Project and user identifiers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Tasks that were changed, including the previous assignee.</returns>
    Task<IReadOnlyList<ClearedMemberTask>> ClearMemberAssignmentsAsync(
        ProjectMemberKey key,
        CancellationToken cancellationToken);
}

/// <summary>
/// Replacement people for a task.
/// </summary>
/// <param name="Task">Tracked task.</param>
/// <param name="UserIds">Replacement user identifiers.</param>
/// <param name="Now">UTC timestamp.</param>
public sealed record TaskPeopleReplace(TaskItem Task, IReadOnlyList<Guid> UserIds, DateTimeOffset Now);

/// <summary>
/// Task whose people were cleared because a project member was removed.
/// </summary>
/// <param name="Task">Tracked task after the member was removed from people.</param>
/// <param name="PreviousAssigneeId">Assignee before the member was cleared, if any.</param>
public sealed record ClearedMemberTask(TaskItem Task, Guid? PreviousAssigneeId);

/// <summary>
/// Permission-aware task list query.
/// </summary>
/// <param name="ActorId">Caller identifier.</param>
/// <param name="IsSystemAdmin">Whether the caller is a system administrator.</param>
/// <param name="ProjectId">Optional project filter.</param>
/// <param name="Status">Optional status identifier or name.</param>
/// <param name="TypeId">Optional type filter.</param>
/// <param name="AssigneeId">Optional assignee filter.</param>
/// <param name="ReporterId">Optional reporter filter.</param>
/// <param name="Search">Optional title or description search.</param>
/// <param name="Sort">Sort field.</param>
/// <param name="SortDescending">Whether sort is descending.</param>
/// <param name="GroupBy">Optional group-by field.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
public sealed record TaskListQuery(
    Guid ActorId,
    bool IsSystemAdmin,
    Guid? ProjectId,
    string? Status,
    Guid? TypeId,
    Guid? AssigneeId,
    Guid? ReporterId,
    string? Search,
    string Sort,
    bool SortDescending,
    string? GroupBy,
    int Page,
    int PageSize);

/// <summary>
/// Page of tasks.
/// </summary>
/// <param name="Items">Tasks on the current page.</param>
/// <param name="TotalCount">Total matching tasks.</param>
public sealed record TaskListPage(IReadOnlyList<TaskItem> Items, int TotalCount);

/// <summary>
/// Group of tasks for a grouped list.
/// </summary>
/// <param name="Key">Group key.</param>
/// <param name="TotalCount">Total tasks in the group.</param>
/// <param name="Items">Current page of tasks in the group.</param>
public sealed record TaskListGroup(string Key, int TotalCount, IReadOnlyList<TaskItem> Items);

using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Projects;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;
using Tasks.Api.Domain.Tasks;

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Loads tasks and enforces visibility and mutation rights.
/// </summary>
public sealed class TaskAccessService
{
    private readonly UserAccessService _users;
    private readonly IProjectRepository _projects;
    private readonly ITaskRepository _tasks;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskAccessService"/> class.
    /// </summary>
    /// <param name="users"><see cref="UserAccessService"/>.</param>
    /// <param name="projects"><see cref="IProjectRepository"/>.</param>
    /// <param name="tasks"><see cref="ITaskRepository"/>.</param>
    public TaskAccessService(UserAccessService users, IProjectRepository projects, ITaskRepository tasks)
    {
        _users = users;
        _projects = projects;
        _tasks = tasks;
    }

    /// <summary>
    /// Ensures the caller is an active user who has changed the password.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The authenticated user.</returns>
    public Task<User> RequireUserAsync(CancellationToken cancellationToken)
    {
        return _users.EnsureActiveUserAsync(cancellationToken);
    }

    /// <summary>
    /// Loads a live task the caller may see. Missing, deleted, hidden, or invisible tasks return 404.
    /// </summary>
    /// <param name="taskId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Task access context.</returns>
    public async Task<TaskAccessContext> RequireVisibleLiveTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var context = await LoadTaskAsync(new TaskLoadRequest(taskId, IncludeDeleted: false, RequireLiveProject: true), cancellationToken)
            .ConfigureAwait(false);
        if (!TaskPermissions.CanView(context.ToCheck()))
        {
            throw new NotFoundAppException("Task was not found.");
        }

        return context;
    }

    /// <summary>
    /// Loads a task, including a soft-deleted one, that the caller may restore or inspect for restore.
    /// </summary>
    /// <param name="taskId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Task access context.</returns>
    public async Task<TaskAccessContext> RequireRestorableTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var context = await LoadTaskAsync(new TaskLoadRequest(taskId, IncludeDeleted: true, RequireLiveProject: true), cancellationToken)
            .ConfigureAwait(false);
        var canSeeDeleted = TaskPermissions.CanView(context.ToCheck())
            || TaskPermissions.CanDeleteOrRestore(context.ToCheck());
        if (!canSeeDeleted)
        {
            throw new NotFoundAppException("Task was not found.");
        }

        if (!context.Task.IsDeleted)
        {
            throw new ConflictAppException("Task is not deleted.");
        }

        if (!TaskPermissions.CanDeleteOrRestore(context.ToCheck()))
        {
            throw new ForbiddenAppException();
        }

        return context;
    }

    /// <summary>
    /// Loads a task for idempotent create replay, including a soft-deleted task.
    /// </summary>
    /// <param name="taskId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Task access context.</returns>
    public Task<TaskAccessContext> RequireReplayTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        return LoadTaskAsync(new TaskLoadRequest(taskId, IncludeDeleted: true, RequireLiveProject: false), cancellationToken);
    }

    /// <summary>
    /// Determines whether the caller may currently access a task, including a soft-deleted task they can restore.
    /// </summary>
    /// <param name="taskId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when the task is visible to the caller.</returns>
    public async Task<bool> CanAccessTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        try
        {
            var context = await LoadTaskAsync(
                    new TaskLoadRequest(taskId, IncludeDeleted: true, RequireLiveProject: true),
                    cancellationToken)
                .ConfigureAwait(false);
            if (TaskPermissions.CanView(context.ToCheck()))
            {
                return true;
            }

            return context.Task.IsDeleted && TaskPermissions.CanDeleteOrRestore(context.ToCheck());
        }
        catch (NotFoundAppException)
        {
            return false;
        }
    }

    /// <summary>
    /// Filters task identifiers to those the caller may currently access.
    /// </summary>
    /// <param name="taskIds"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Visible task identifiers.</returns>
    public async Task<IReadOnlyList<Guid>> FilterVisibleTaskIdsAsync(
        IReadOnlyList<Guid> taskIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(taskIds);
        var actor = await RequireUserAsync(cancellationToken).ConfigureAwait(false);
        var distinct = taskIds.Distinct().ToList();
        if (distinct.Count == 0)
        {
            return [];
        }

        var tasks = await _tasks.ListByIdsAsync(distinct, cancellationToken).ConfigureAwait(false);
        var projectIds = tasks.Select(task => task.ProjectId).Distinct().ToList();
        var projects = (await _projects.ListByIdsAsync(projectIds, cancellationToken).ConfigureAwait(false))
            .ToDictionary(project => project.Id);
        var memberships = (await _projects.ListMembersForUserAsync(
                new UserProjectMembershipQuery(actor.Id, projectIds),
                cancellationToken)
            .ConfigureAwait(false))
            .ToDictionary(member => member.ProjectId);

        var visible = new List<Guid>();
        foreach (var task in tasks)
        {
            if (!projects.TryGetValue(task.ProjectId, out var project) || project.IsDeleted)
            {
                continue;
            }

            memberships.TryGetValue(task.ProjectId, out var membership);
            var context = new TaskAccessContext(actor, project, membership, task);
            if (TaskPermissions.CanView(context.ToCheck())
                || (task.IsDeleted && TaskPermissions.CanDeleteOrRestore(context.ToCheck())))
            {
                visible.Add(task.Id);
            }
        }

        return visible;
    }

    /// <summary>
    /// Loads a live project the caller may create a task in.
    /// </summary>
    /// <param name="projectId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Caller, project, and optional membership.</returns>
    public async Task<ProjectAccessContext> RequireCreateAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var actor = await RequireUserAsync(cancellationToken).ConfigureAwait(false);
        var project = await _projects.GetByIdAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (project is null || project.IsDeleted)
        {
            throw new NotFoundAppException("Project was not found.");
        }

        var membership = await _projects.GetMemberAsync(
            new ProjectMemberKey(project.Id, actor.Id),
            cancellationToken).ConfigureAwait(false);
        if (!ProjectPermissions.CanViewProject(new ProjectAccessCheck(actor, membership))
            && !actor.IsSystemAdmin)
        {
            throw new NotFoundAppException("Project was not found.");
        }

        if (!TaskPermissions.CanCreate(new ProjectAccessCheck(actor, membership)))
        {
            throw new ForbiddenAppException();
        }

        return new ProjectAccessContext(actor, project, membership);
    }

    private async Task<TaskAccessContext> LoadTaskAsync(TaskLoadRequest request, CancellationToken cancellationToken)
    {
        var actor = await RequireUserAsync(cancellationToken).ConfigureAwait(false);
        var task = await _tasks.GetByIdAsync(request.TaskId, cancellationToken).ConfigureAwait(false);
        if (task is null)
        {
            throw new NotFoundAppException("Task was not found.");
        }

        if (!request.IncludeDeleted && task.IsDeleted)
        {
            throw new NotFoundAppException("Task was not found.");
        }

        var project = await _projects.GetByIdAsync(task.ProjectId, cancellationToken).ConfigureAwait(false);
        if (project is null || (request.RequireLiveProject && project.IsDeleted))
        {
            throw new NotFoundAppException("Task was not found.");
        }

        var membership = await _projects.GetMemberAsync(
            new ProjectMemberKey(project.Id, actor.Id),
            cancellationToken).ConfigureAwait(false);
        return new TaskAccessContext(actor, project, membership, task);
    }
}

/// <summary>
/// Whether a deleted task may be loaded.
/// </summary>
/// <param name="TaskId"><see cref="Guid"/>.</param>
/// <param name="IncludeDeleted">Whether soft-deleted tasks are loaded.</param>
/// <param name="RequireLiveProject">Whether a soft-deleted project hides the task.</param>
internal sealed record TaskLoadRequest(Guid TaskId, bool IncludeDeleted, bool RequireLiveProject);

/// <summary>
/// Caller, project, membership, and task for an authorized task operation.
/// </summary>
/// <param name="Actor"><see cref="User"/>.</param>
/// <param name="Project"><see cref="Project"/>.</param>
/// <param name="Membership"><see cref="ProjectMember"/>.</param>
/// <param name="Task"><see cref="TaskItem"/>.</param>
public sealed record TaskAccessContext(User Actor, Project Project, ProjectMember? Membership, TaskItem Task)
{
    /// <summary>
    /// Builds a permission check from the loaded context.
    /// </summary>
    /// <returns>Permission check.</returns>
    public TaskAccessCheck ToCheck()
    {
        return new TaskAccessCheck(
            Actor,
            Membership,
            Task,
            Task.CoAuthors.Select(item => item.UserId).ToList(),
            Task.Watchers.Select(item => item.UserId).ToList());
    }
}

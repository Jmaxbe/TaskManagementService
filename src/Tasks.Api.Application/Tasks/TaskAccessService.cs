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
    /// <param name="users">Authenticated-user gate.</param>
    /// <param name="projects">Project repository.</param>
    /// <param name="tasks">Task repository.</param>
    public TaskAccessService(UserAccessService users, IProjectRepository projects, ITaskRepository tasks)
    {
        _users = users;
        _projects = projects;
        _tasks = tasks;
    }

    /// <summary>
    /// Ensures the caller is an active user who has changed the password.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The authenticated user.</returns>
    public Task<User> RequireUserAsync(CancellationToken cancellationToken)
    {
        return _users.EnsureActiveUserAsync(cancellationToken);
    }

    /// <summary>
    /// Loads a live task the caller may see. Missing, deleted, hidden, or invisible tasks return 404.
    /// </summary>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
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
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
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
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Task access context.</returns>
    public Task<TaskAccessContext> RequireReplayTaskAsync(Guid taskId, CancellationToken cancellationToken)
    {
        return LoadTaskAsync(new TaskLoadRequest(taskId, IncludeDeleted: true, RequireLiveProject: false), cancellationToken);
    }

    /// <summary>
    /// Loads a live project the caller may create a task in.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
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
/// <param name="TaskId">Task identifier.</param>
/// <param name="IncludeDeleted">Whether soft-deleted tasks are loaded.</param>
/// <param name="RequireLiveProject">Whether a soft-deleted project hides the task.</param>
internal sealed record TaskLoadRequest(Guid TaskId, bool IncludeDeleted, bool RequireLiveProject);

/// <summary>
/// Caller, project, membership, and task for an authorized task operation.
/// </summary>
/// <param name="Actor">Authenticated actor.</param>
/// <param name="Project">Owning project.</param>
/// <param name="Membership">Actor membership, if any.</param>
/// <param name="Task">Target task.</param>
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

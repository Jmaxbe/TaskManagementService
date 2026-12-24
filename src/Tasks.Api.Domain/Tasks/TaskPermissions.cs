using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Domain.Tasks;

/// <summary>
/// Permission checks for tasks and comments.
/// </summary>
public static class TaskPermissions
{
    /// <summary>
    /// Determines whether the actor is on the task as reporter, assignee, coauthor, or watcher.
    /// </summary>
    /// <param name="request">Actor and task people.</param>
    /// <returns><see langword="true"/> when the actor is on the task.</returns>
    public static bool IsOnTask(TaskPeopleCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Task);
        if (request.Task.ReporterId == request.ActorId || request.Task.AssigneeId == request.ActorId)
        {
            return true;
        }

        return request.CoAuthorIds.Contains(request.ActorId) || request.WatcherIds.Contains(request.ActorId);
    }

    /// <summary>
    /// Determines whether the actor may view a live task in a live project.
    /// </summary>
    /// <param name="request">Actor, membership, and task people.</param>
    /// <returns><see langword="true"/> when the task is visible.</returns>
    public static bool CanView(TaskAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Actor);
        if (!request.Actor.IsActive)
        {
            return false;
        }

        if (request.Actor.IsSystemAdmin)
        {
            return true;
        }

        if (request.Membership?.Role is ProjectRole.Owner or ProjectRole.Admin or ProjectRole.Member)
        {
            return true;
        }

        return IsOnTask(ToPeople(request));
    }

    /// <summary>
    /// Determines whether the actor may create a task in the project.
    /// </summary>
    /// <param name="request">Actor and membership.</param>
    /// <returns><see langword="true"/> for a system administrator or a non-viewer project member.</returns>
    public static bool CanCreate(ProjectAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Actor);
        if (!request.Actor.IsActive)
        {
            return false;
        }

        if (request.Actor.IsSystemAdmin)
        {
            return true;
        }

        return request.Membership?.Role is ProjectRole.Owner or ProjectRole.Admin or ProjectRole.Member;
    }

    /// <summary>
    /// Determines whether the actor may edit task fields and people other than assignment.
    /// Watchers are read-only.
    /// </summary>
    /// <param name="request">Actor, membership, and task people.</param>
    /// <returns><see langword="true"/> when editing is allowed.</returns>
    public static bool CanEdit(TaskAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!CanView(request))
        {
            return false;
        }

        if (IsOwnerOrAdmin(request.Membership))
        {
            return true;
        }

        return request.Task.ReporterId == request.Actor.Id
            || request.Task.AssigneeId == request.Actor.Id
            || request.CoAuthorIds.Contains(request.Actor.Id);
    }

    /// <summary>
    /// Determines whether the actor may change the assignee.
    /// </summary>
    /// <param name="request">Actor, membership, and task people.</param>
    /// <returns><see langword="true"/> for reporter, coauthor, owner, or admin.</returns>
    public static bool CanAssign(TaskAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!CanView(request))
        {
            return false;
        }

        if (IsOwnerOrAdmin(request.Membership))
        {
            return true;
        }

        return request.Task.ReporterId == request.Actor.Id || request.CoAuthorIds.Contains(request.Actor.Id);
    }

    /// <summary>
    /// Determines whether the actor may change status. Uses the same rights as field edits.
    /// </summary>
    /// <param name="request">Actor, membership, and task people.</param>
    /// <returns><see langword="true"/> when a status change is allowed.</returns>
    public static bool CanChangeStatus(TaskAccessCheck request)
    {
        return CanEdit(request);
    }

    /// <summary>
    /// Determines whether the actor may take an unassigned task.
    /// Watchers stay read-only. A project Viewer cannot take a task.
    /// </summary>
    /// <param name="request">Actor, membership, and task people.</param>
    /// <returns><see langword="true"/> for Owner, Admin, or Member who can see the unassigned task.</returns>
    public static bool CanTake(TaskAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return CanView(request)
            && request.Membership?.Role is ProjectRole.Owner or ProjectRole.Admin or ProjectRole.Member
            && request.Task.AssigneeId is null;
    }

    /// <summary>
    /// Determines whether the actor may soft-delete or restore the task.
    /// </summary>
    /// <param name="request">Actor, membership, and task people.</param>
    /// <returns><see langword="true"/> for reporter, owner, admin, or system administrator.</returns>
    public static bool CanDeleteOrRestore(TaskAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Actor);
        if (!request.Actor.IsActive)
        {
            return false;
        }

        if (request.Actor.IsSystemAdmin)
        {
            return true;
        }

        if (!CanView(request) && request.Task.ReporterId != request.Actor.Id)
        {
            return false;
        }

        return request.Task.ReporterId == request.Actor.Id || IsOwnerOrAdmin(request.Membership);
    }

    /// <summary>
    /// Determines whether the actor may comment. Anyone who can see the task may comment.
    /// </summary>
    /// <param name="request">Actor, membership, and task people.</param>
    /// <returns><see langword="true"/> when commenting is allowed.</returns>
    public static bool CanComment(TaskAccessCheck request)
    {
        return CanView(request);
    }

    /// <summary>
    /// Determines whether the actor may edit a comment. Only the author may edit.
    /// </summary>
    /// <param name="request">Actor, comment, and task access.</param>
    /// <returns><see langword="true"/> when the actor is the author and can see the task.</returns>
    public static bool CanEditComment(CommentAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Comment);
        return CanView(request.TaskAccess) && request.Comment.AuthorId == request.TaskAccess.Actor.Id;
    }

    /// <summary>
    /// Determines whether the actor may delete a comment.
    /// </summary>
    /// <param name="request">Actor, comment, and task access.</param>
    /// <returns><see langword="true"/> for the author, project owner/admin, or system administrator.</returns>
    public static bool CanDeleteComment(CommentAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Comment);
        ArgumentNullException.ThrowIfNull(request.TaskAccess.Actor);
        if (!CanView(request.TaskAccess))
        {
            return false;
        }

        if (request.Comment.AuthorId == request.TaskAccess.Actor.Id)
        {
            return true;
        }

        return request.TaskAccess.Actor.IsSystemAdmin || IsOwnerOrAdmin(request.TaskAccess.Membership);
    }

    private static bool IsOwnerOrAdmin(ProjectMember? membership)
    {
        return membership?.Role is ProjectRole.Owner or ProjectRole.Admin;
    }

    private static TaskPeopleCheck ToPeople(TaskAccessCheck request)
    {
        return new TaskPeopleCheck(request.Actor.Id, request.Task, request.CoAuthorIds, request.WatcherIds);
    }
}

/// <summary>
/// Actor identifier and people on a task.
/// </summary>
/// <param name="ActorId">Actor user identifier.</param>
/// <param name="Task">Task being checked.</param>
/// <param name="CoAuthorIds">Coauthor identifiers.</param>
/// <param name="WatcherIds">Watcher identifiers.</param>
public sealed record TaskPeopleCheck(
    Guid ActorId,
    TaskItem Task,
    IReadOnlyCollection<Guid> CoAuthorIds,
    IReadOnlyCollection<Guid> WatcherIds);

/// <summary>
/// Actor, membership, and task people used for permission checks.
/// </summary>
/// <param name="Actor">Authenticated actor.</param>
/// <param name="Membership">Membership in the task project, if any.</param>
/// <param name="Task">Task being checked.</param>
/// <param name="CoAuthorIds">Coauthor identifiers.</param>
/// <param name="WatcherIds">Watcher identifiers.</param>
public sealed record TaskAccessCheck(
    User Actor,
    ProjectMember? Membership,
    TaskItem Task,
    IReadOnlyCollection<Guid> CoAuthorIds,
    IReadOnlyCollection<Guid> WatcherIds);

/// <summary>
/// Comment and task access used for comment permission checks.
/// </summary>
/// <param name="TaskAccess">Task access of the actor.</param>
/// <param name="Comment">Comment being checked.</param>
public sealed record CommentAccessCheck(TaskAccessCheck TaskAccess, Comment Comment);

using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Application.Projects;

/// <summary>
/// Lists and manages project members.
/// </summary>
public sealed class ProjectMemberService
{
    private readonly IProjectRepository _projects;
    private readonly IUserRepository _users;
    private readonly ITaskRepository _tasks;
    private readonly IAvatarUrlBuilder _avatarUrls;
    private readonly ITaskDomainEventSink _events;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ProjectAccessService _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectMemberService"/> class.
    /// </summary>
    /// <param name="projects"><see cref="IProjectRepository"/>.</param>
    /// <param name="users"><see cref="IUserRepository"/>.</param>
    /// <param name="tasks"><see cref="ITaskRepository"/>.</param>
    /// <param name="avatarUrls"><see cref="IAvatarUrlBuilder"/>.</param>
    /// <param name="events"><see cref="ITaskDomainEventSink"/>.</param>
    /// <param name="unitOfWork"><see cref="IUnitOfWork"/>.</param>
    /// <param name="clock"><see cref="IClock"/>.</param>
    /// <param name="access"><see cref="ProjectAccessService"/>.</param>
    public ProjectMemberService(
        IProjectRepository projects,
        IUserRepository users,
        ITaskRepository tasks,
        IAvatarUrlBuilder avatarUrls,
        ITaskDomainEventSink events,
        IUnitOfWork unitOfWork,
        IClock clock,
        ProjectAccessService access)
    {
        _projects = projects;
        _users = users;
        _tasks = tasks;
        _avatarUrls = avatarUrls;
        _events = events;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _access = access;
    }

    /// <summary>
    /// Lists members of a visible live project.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Members with avatar URLs.</returns>
    public async Task<IEnumerable<ProjectMemberResponse>> ListAsync(Guid projectId, CancellationToken cancellationToken)
    {
        await _access.RequireVisibleLiveProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        var members = await _projects.ListMembersAsync(projectId, cancellationToken).ConfigureAwait(false);
        var users = await _users.ListByIdsAsync(members.Select(member => member.UserId).ToList(), cancellationToken)
            .ConfigureAwait(false);
        var usersById = users.ToDictionary(user => user.Id);
        return members
            .Where(member => usersById.ContainsKey(member.UserId))
            .Select(member => ProjectMappings.ToMember(
                new ProjectMemberMap(member, usersById[member.UserId]),
                _avatarUrls))
            .ToList();
    }

    /// <summary>
    /// Adds a member with role Admin, Member, or Viewer.
    /// </summary>
    /// <param name="command"><see cref="AddProjectMemberCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The added member.</returns>
    public async Task<ProjectMemberResponse> AddAsync(AddProjectMemberCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireConfigureAsync(command.ProjectId, cancellationToken).ConfigureAwait(false);
        var role = ProjectInputValidator.RequireAssignableRole(command.Body.Role);
        var user = await _users.GetByIdAsync(command.Body.UserId, cancellationToken).ConfigureAwait(false);
        if (user is null || !user.IsActive)
        {
            throw new NotFoundAppException("User was not found.");
        }

        var existing = await _projects.GetMemberAsync(
            new ProjectMemberKey(context.Project.Id, user.Id),
            cancellationToken).ConfigureAwait(false);
        if (existing is not null)
        {
            throw new ConflictAppException("The user is already a member of this project.");
        }

        var member = new ProjectMember
        {
            ProjectId = context.Project.Id,
            UserId = user.Id,
            Role = role,
            CreatedAt = _clock.UtcNow,
        };
        await _projects.AddMemberAsync(member, cancellationToken).ConfigureAwait(false);
        context.Project.UpdatedAt = member.CreatedAt;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToMember(new ProjectMemberMap(member, user), _avatarUrls);
    }

    /// <summary>
    /// Changes a member role to Admin, Member, or Viewer. The owner role cannot be changed here.
    /// </summary>
    /// <param name="command"><see cref="UpdateProjectMemberRoleCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated member.</returns>
    public async Task<ProjectMemberResponse> UpdateRoleAsync(
        UpdateProjectMemberRoleCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        ArgumentNullException.ThrowIfNull(command.Route);
        var context = await _access.RequireConfigureAsync(command.Route.ProjectId, cancellationToken).ConfigureAwait(false);
        var role = ProjectInputValidator.RequireAssignableRole(command.Body.Role);
        var member = await RequireMemberAsync(
            new ProjectMemberKey(context.Project.Id, command.Route.UserId),
            cancellationToken).ConfigureAwait(false);
        if (member.Role == ProjectRole.Owner)
        {
            throw new ConflictAppException("The owner role can be changed only by transferring ownership.");
        }

        member.Role = role;
        context.Project.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        var user = await _users.GetByIdAsync(member.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("User was not found.");
        return ProjectMappings.ToMember(new ProjectMemberMap(member, user), _avatarUrls);
    }

    /// <summary>
    /// Removes a member and clears that user from assignee, coauthor, and watcher on all project tasks.
    /// The owner cannot be removed.
    /// </summary>
    /// <param name="command"><see cref="RemoveProjectMemberCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the member is removed.</returns>
    public async Task RemoveAsync(RemoveProjectMemberCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Route);
        var context = await _access.RequireConfigureAsync(command.Route.ProjectId, cancellationToken).ConfigureAwait(false);
        var member = await RequireMemberAsync(
            new ProjectMemberKey(context.Project.Id, command.Route.UserId),
            cancellationToken).ConfigureAwait(false);
        if (member.Role == ProjectRole.Owner)
        {
            throw new ConflictAppException("The project owner cannot be removed.");
        }

        var cleared = await _tasks.ClearMemberAssignmentsAsync(
            new ProjectMemberKey(context.Project.Id, member.UserId),
            cancellationToken).ConfigureAwait(false);
        foreach (var item in cleared)
        {
            await RecordMemberRemovalEventsAsync(
                new MemberRemovalEventNotice(context, item),
                cancellationToken).ConfigureAwait(false);
        }

        _projects.RemoveMember(member);
        context.Project.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Transfers ownership to an existing member. The previous owner becomes an admin.
    /// </summary>
    /// <param name="command"><see cref="TransferProjectOwnershipCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The new owner membership.</returns>
    public async Task<ProjectMemberResponse> TransferOwnershipAsync(
        TransferProjectOwnershipCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireVisibleLiveProjectAsync(command.ProjectId, cancellationToken)
            .ConfigureAwait(false);
        if (!ProjectPermissions.CanTransferOwnership(context.Membership))
        {
            throw new ForbiddenAppException();
        }

        if (command.Body.UserId == context.Actor.Id)
        {
            throw new ConflictAppException("The current owner already owns this project.");
        }

        var newOwner = await RequireMemberAsync(
            new ProjectMemberKey(context.Project.Id, command.Body.UserId),
            cancellationToken).ConfigureAwait(false);
        var currentOwner = context.Membership
            ?? throw new ForbiddenAppException();

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                currentOwner.Role = ProjectRole.Admin;
                context.Project.UpdatedAt = _clock.UtcNow;
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                newOwner.Role = ProjectRole.Owner;
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);

        var user = await _users.GetByIdAsync(newOwner.UserId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("User was not found.");
        return ProjectMappings.ToMember(new ProjectMemberMap(newOwner, user), _avatarUrls);
    }

    private async Task<ProjectMember> RequireMemberAsync(ProjectMemberKey key, CancellationToken cancellationToken)
    {
        return await _projects.GetMemberAsync(key, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("Project member was not found.");
    }

    private async Task RecordMemberRemovalEventsAsync(
        MemberRemovalEventNotice notice,
        CancellationToken cancellationToken)
    {
        var task = notice.Cleared.Task;
        var occurredAt = _clock.UtcNow;
        await _events.RecordAsync(
            new TaskDomainEvent(
                Guid.NewGuid(),
                occurredAt,
                notice.Context.Actor.Id,
                notice.Context.Project.Id,
                task.Id,
                "TaskUpdated",
                new
                {
                    title = task.Title,
                    description = task.Description,
                    typeId = task.TypeId,
                    previousAssigneeId = notice.Cleared.PreviousAssigneeId,
                    assigneeId = task.AssigneeId,
                    coAuthorIds = task.CoAuthors.Select(item => item.UserId).ToList(),
                    watcherIds = task.Watchers.Select(item => item.UserId).ToList(),
                }),
            cancellationToken).ConfigureAwait(false);

        if (notice.Cleared.PreviousAssigneeId == task.AssigneeId)
        {
            return;
        }

        await _events.RecordAsync(
            new TaskDomainEvent(
                Guid.NewGuid(),
                occurredAt,
                notice.Context.Actor.Id,
                notice.Context.Project.Id,
                task.Id,
                "TaskAssigned",
                new
                {
                    previousAssigneeId = notice.Cleared.PreviousAssigneeId,
                    assigneeId = task.AssigneeId,
                }),
            cancellationToken).ConfigureAwait(false);
    }
}

internal sealed record MemberRemovalEventNotice(ProjectAccessContext Context, ClearedMemberTask Cleared);

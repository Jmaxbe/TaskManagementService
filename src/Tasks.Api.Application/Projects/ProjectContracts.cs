using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Application.Projects;

/// <summary>
/// Request to create a project.
/// </summary>
/// <param name="Name">Project name, 1..200 characters.</param>
public sealed record CreateProjectRequest(string? Name);

/// <summary>
/// Request to update a project.
/// </summary>
/// <param name="Name">Replacement project name.</param>
public sealed record UpdateProjectRequest(string? Name);

/// <summary>
/// Project list or detail payload.
/// </summary>
/// <param name="Id">Project identifier.</param>
/// <param name="Name">Project name.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="UpdatedAt">UTC last-update timestamp.</param>
public sealed record ProjectResponse(
    Guid Id,
    string Name,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Request to add a project member.
/// </summary>
/// <param name="UserId">User to add.</param>
/// <param name="Role">Assignable role: Admin, Member, or Viewer.</param>
public sealed record AddProjectMemberRequest(Guid UserId, string? Role);

/// <summary>
/// Request to change a member role.
/// </summary>
/// <param name="Role">Assignable role: Admin, Member, or Viewer.</param>
public sealed record UpdateProjectMemberRoleRequest(string? Role);

/// <summary>
/// Request to transfer project ownership.
/// </summary>
/// <param name="UserId">Existing member who becomes the new owner.</param>
public sealed record TransferProjectOwnershipRequest(Guid UserId);

/// <summary>
/// Project member payload.
/// </summary>
/// <param name="UserId">User identifier.</param>
/// <param name="Email">Email address.</param>
/// <param name="DisplayName">Formatted display name.</param>
/// <param name="AvatarUrl">Avatar URL.</param>
/// <param name="Role">Project role.</param>
public sealed record ProjectMemberResponse(
    Guid UserId,
    string Email,
    string DisplayName,
    string AvatarUrl,
    string Role);

/// <summary>
/// Request to create a task type.
/// </summary>
/// <param name="Name">Type name.</param>
/// <param name="Description">Optional description.</param>
public sealed record CreateTaskTypeRequest(string? Name, string? Description);

/// <summary>
/// Request to update a task type.
/// </summary>
/// <param name="Name">Type name.</param>
/// <param name="Description">Optional description.</param>
/// <param name="IsActive">Whether the type is active.</param>
public sealed record UpdateTaskTypeRequest(string? Name, string? Description, bool? IsActive);

/// <summary>
/// Task type payload including workflow.
/// </summary>
/// <param name="Id">Type identifier.</param>
/// <param name="ProjectId">Owning project identifier.</param>
/// <param name="Name">Type name.</param>
/// <param name="Description">Optional description.</param>
/// <param name="IsActive">Whether the type is active.</param>
/// <param name="Statuses"><see cref="TaskTypeStatusResponse"/>.</param>
/// <param name="Transitions"><see cref="TaskTypeTransitionResponse"/>.</param>
public sealed record TaskTypeResponse(
    Guid Id,
    Guid ProjectId,
    string Name,
    string? Description,
    bool IsActive,
    IEnumerable<TaskTypeStatusResponse> Statuses,
    IEnumerable<TaskTypeTransitionResponse> Transitions);

/// <summary>
/// Request to create a status on a type.
/// </summary>
/// <param name="Name">Status name.</param>
/// <param name="Order">Display order.</param>
/// <param name="IsInitial">Whether new tasks start here.</param>
/// <param name="IsFinal">Whether this is a final status.</param>
public sealed record CreateTaskTypeStatusRequest(string? Name, int? Order, bool? IsInitial, bool? IsFinal);

/// <summary>
/// Request to update a status.
/// </summary>
/// <param name="Name">Status name.</param>
/// <param name="Order">Display order.</param>
/// <param name="IsInitial">Whether new tasks start here.</param>
/// <param name="IsFinal">Whether this is a final status.</param>
public sealed record UpdateTaskTypeStatusRequest(string? Name, int? Order, bool? IsInitial, bool? IsFinal);

/// <summary>
/// Status payload.
/// </summary>
/// <param name="StatusId">Status identifier.</param>
/// <param name="Name">Status name.</param>
/// <param name="Order">Display order.</param>
/// <param name="IsInitial">Whether new tasks start here.</param>
/// <param name="IsFinal">Whether this is a final status.</param>
public sealed record TaskTypeStatusResponse(
    Guid StatusId,
    string Name,
    int Order,
    bool IsInitial,
    bool IsFinal);

/// <summary>
/// Transition payload.
/// </summary>
/// <param name="FromStatusId">Source status identifier.</param>
/// <param name="ToStatusId">Destination status identifier.</param>
public sealed record TaskTypeTransitionResponse(Guid FromStatusId, Guid ToStatusId);

/// <summary>
/// Replacement set of transitions for a type.
/// </summary>
/// <param name="Transitions"><see cref="TaskTypeTransitionResponse"/>.</param>
public sealed record ReplaceTaskTypeTransitionsRequest(IEnumerable<TaskTypeTransitionResponse>? Transitions);

/// <summary>
/// Update command combining the route id and body.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="Body"><see cref="UpdateProjectRequest"/>.</param>
public sealed record UpdateProjectCommand(Guid ProjectId, UpdateProjectRequest Body);

/// <summary>
/// Add-member command combining the route id and body.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="Body"><see cref="AddProjectMemberRequest"/>.</param>
public sealed record AddProjectMemberCommand(Guid ProjectId, AddProjectMemberRequest Body);

/// <summary>
/// Project identifier from the route.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
public sealed record ProjectRoute(Guid ProjectId);

/// <summary>
/// Project and member identifiers from the route.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="UserId">Member user identifier.</param>
public sealed record ProjectMemberRoute(Guid ProjectId, Guid UserId);

/// <summary>
/// Role-update command combining route identifiers and body.
/// </summary>
/// <param name="Route"><see cref="ProjectMemberRoute"/>.</param>
/// <param name="Body"><see cref="UpdateProjectMemberRoleRequest"/>.</param>
public sealed record UpdateProjectMemberRoleCommand(ProjectMemberRoute Route, UpdateProjectMemberRoleRequest Body);

/// <summary>
/// Remove-member command.
/// </summary>
/// <param name="Route"><see cref="ProjectMemberRoute"/>.</param>
public sealed record RemoveProjectMemberCommand(ProjectMemberRoute Route);

/// <summary>
/// Transfer-ownership command.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="Body"><see cref="TransferProjectOwnershipRequest"/>.</param>
public sealed record TransferProjectOwnershipCommand(Guid ProjectId, TransferProjectOwnershipRequest Body);

/// <summary>
/// Create-type command.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="Body"><see cref="CreateTaskTypeRequest"/>.</param>
public sealed record CreateTaskTypeCommand(Guid ProjectId, CreateTaskTypeRequest Body);

/// <summary>
/// Update-type command.
/// </summary>
/// <param name="Key"><see cref="TaskTypeRoute"/>.</param>
/// <param name="Body"><see cref="UpdateTaskTypeRequest"/>.</param>
public sealed record UpdateTaskTypeCommand(TaskTypeRoute Key, UpdateTaskTypeRequest Body);

/// <summary>
/// Project and type identifiers from the route.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="TypeId">Type identifier.</param>
public sealed record TaskTypeRoute(Guid ProjectId, Guid TypeId);

/// <summary>
/// Create-status command.
/// </summary>
/// <param name="Key"><see cref="TaskTypeRoute"/>.</param>
/// <param name="Body"><see cref="CreateTaskTypeStatusRequest"/>.</param>
public sealed record CreateTaskTypeStatusCommand(TaskTypeRoute Key, CreateTaskTypeStatusRequest Body);

/// <summary>
/// Update-status command.
/// </summary>
/// <param name="Key"><see cref="TaskTypeStatusRoute"/>.</param>
/// <param name="Body"><see cref="UpdateTaskTypeStatusRequest"/>.</param>
public sealed record UpdateTaskTypeStatusCommand(TaskTypeStatusRoute Key, UpdateTaskTypeStatusRequest Body);

/// <summary>
/// Delete-status command.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="TypeId">Type identifier.</param>
/// <param name="StatusId">Status identifier.</param>
public sealed record TaskTypeStatusRoute(Guid ProjectId, Guid TypeId, Guid StatusId);

/// <summary>
/// Replace-transitions command.
/// </summary>
/// <param name="Key"><see cref="TaskTypeRoute"/>.</param>
/// <param name="Body"><see cref="ReplaceTaskTypeTransitionsRequest"/>.</param>
public sealed record ReplaceTaskTypeTransitionsCommand(TaskTypeRoute Key, ReplaceTaskTypeTransitionsRequest Body);

/// <summary>
/// Parsed assignable project role.
/// </summary>
/// <param name="Role"><see cref="ProjectRole"/>.</param>
public sealed record ParsedProjectRole(ProjectRole Role);

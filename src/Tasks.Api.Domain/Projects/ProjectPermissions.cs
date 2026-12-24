using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Domain.Projects;

/// <summary>
/// Permission checks for projects, members, types, and workflow.
/// </summary>
public static class ProjectPermissions
{
    /// <summary>
    /// Determines whether the actor may create a project.
    /// </summary>
    /// <param name="actor"><see cref="User"/>.</param>
    /// <returns><see langword="true"/> for an active system administrator or a user with <c>CanCreateProjects</c>.</returns>
    public static bool CanCreateProject(User actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return actor.IsActive && (actor.IsSystemAdmin || actor.CanCreateProjects);
    }

    /// <summary>
    /// Determines whether the actor may list every live project.
    /// </summary>
    /// <param name="actor"><see cref="User"/>.</param>
    /// <returns><see langword="true"/> for an active system administrator.</returns>
    public static bool CanListAllProjects(User actor)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return actor.IsActive && actor.IsSystemAdmin;
    }

    /// <summary>
    /// Determines whether the actor may view a live project.
    /// </summary>
    /// <param name="request"><see cref="ProjectAccessCheck"/>.</param>
    /// <returns><see langword="true"/> when the actor is a member or a system administrator.</returns>
    public static bool CanViewProject(ProjectAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Actor);
        return request.Actor.IsActive && (request.Actor.IsSystemAdmin || request.Membership is not null);
    }

    /// <summary>
    /// Determines whether the actor may update project details.
    /// </summary>
    /// <param name="membership"><see cref="ProjectMember"/>.</param>
    /// <returns><see langword="true"/> for owner or admin.</returns>
    public static bool CanUpdateProject(ProjectMember? membership)
    {
        return IsOwnerOrAdmin(membership);
    }

    /// <summary>
    /// Determines whether the actor may manage members, types, statuses, and transitions.
    /// </summary>
    /// <param name="membership"><see cref="ProjectMember"/>.</param>
    /// <returns><see langword="true"/> for owner or admin.</returns>
    public static bool CanConfigureProject(ProjectMember? membership)
    {
        return IsOwnerOrAdmin(membership);
    }

    /// <summary>
    /// Determines whether the actor may soft-delete the project.
    /// </summary>
    /// <param name="membership"><see cref="ProjectMember"/>.</param>
    /// <returns><see langword="true"/> only for the owner.</returns>
    public static bool CanDeleteProject(ProjectMember? membership)
    {
        return membership?.Role == ProjectRole.Owner;
    }

    /// <summary>
    /// Determines whether the actor may restore a soft-deleted project.
    /// </summary>
    /// <param name="request"><see cref="ProjectAccessCheck"/>.</param>
    /// <returns><see langword="true"/> for the owner or a system administrator.</returns>
    public static bool CanRestoreProject(ProjectAccessCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Actor);
        return request.Actor.IsActive
            && (request.Actor.IsSystemAdmin || request.Membership?.Role == ProjectRole.Owner);
    }

    /// <summary>
    /// Determines whether the actor may transfer ownership.
    /// </summary>
    /// <param name="membership"><see cref="ProjectMember"/>.</param>
    /// <returns><see langword="true"/> only for the owner.</returns>
    public static bool CanTransferOwnership(ProjectMember? membership)
    {
        return membership?.Role == ProjectRole.Owner;
    }

    /// <summary>
    /// Determines whether a role may be assigned through member APIs.
    /// </summary>
    /// <param name="role"><see cref="ProjectRole"/>.</param>
    /// <returns><see langword="true"/> for admin, member, or viewer.</returns>
    public static bool IsAssignableMemberRole(ProjectRole role)
    {
        return role is ProjectRole.Admin or ProjectRole.Member or ProjectRole.Viewer;
    }

    private static bool IsOwnerOrAdmin(ProjectMember? membership)
    {
        return membership?.Role is ProjectRole.Owner or ProjectRole.Admin;
    }
}

/// <summary>
/// Actor and optional membership used for project permission checks.
/// </summary>
/// <param name="Actor"><see cref="User"/>.</param>
/// <param name="Membership"><see cref="ProjectMember"/>.</param>
public sealed record ProjectAccessCheck(User Actor, ProjectMember? Membership);

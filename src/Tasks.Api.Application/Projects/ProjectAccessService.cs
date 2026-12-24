using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Application.Projects;

/// <summary>
/// Loads the caller and enforces project visibility and configuration rights.
/// </summary>
public sealed class ProjectAccessService
{
    private readonly UserAccessService _access;
    private readonly IProjectRepository _projects;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectAccessService"/> class.
    /// </summary>
    /// <param name="access"><see cref="UserAccessService"/>.</param>
    /// <param name="projects"><see cref="IProjectRepository"/>.</param>
    public ProjectAccessService(UserAccessService access, IProjectRepository projects)
    {
        _access = access;
        _projects = projects;
    }

    /// <summary>
    /// Ensures the caller is an active user who has changed the password.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The authenticated user.</returns>
    public Task<User> RequireUserAsync(CancellationToken cancellationToken)
    {
        return _access.EnsureActiveUserAsync(cancellationToken);
    }

    /// <summary>
    /// Loads a live project visible to the caller.
    /// </summary>
    /// <param name="projectId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Caller, project, and optional membership.</returns>
    public async Task<ProjectAccessContext> RequireVisibleLiveProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken)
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
        if (!ProjectPermissions.CanViewProject(new ProjectAccessCheck(actor, membership)))
        {
            throw new NotFoundAppException("Project was not found.");
        }

        return new ProjectAccessContext(actor, project, membership);
    }

    /// <summary>
    /// Loads a live project the caller may configure.
    /// </summary>
    /// <param name="projectId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Caller, project, and membership.</returns>
    public async Task<ProjectAccessContext> RequireConfigureAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var context = await RequireVisibleLiveProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (!ProjectPermissions.CanConfigureProject(context.Membership))
        {
            throw new ForbiddenAppException();
        }

        return context;
    }

    /// <summary>
    /// Loads a live project the caller may update.
    /// </summary>
    /// <param name="projectId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Caller, project, and membership.</returns>
    public async Task<ProjectAccessContext> RequireUpdateAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var context = await RequireVisibleLiveProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (!ProjectPermissions.CanUpdateProject(context.Membership))
        {
            throw new ForbiddenAppException();
        }

        return context;
    }

    /// <summary>
    /// Loads a live project the caller owns.
    /// </summary>
    /// <param name="projectId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Caller, project, and membership.</returns>
    public async Task<ProjectAccessContext> RequireOwnerAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var context = await RequireVisibleLiveProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (!ProjectPermissions.CanDeleteProject(context.Membership))
        {
            throw new ForbiddenAppException();
        }

        return context;
    }

    /// <summary>
    /// Loads a project, including a soft-deleted one, that the caller may restore.
    /// </summary>
    /// <param name="projectId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Caller, project, and optional membership.</returns>
    public async Task<ProjectAccessContext> RequireRestorableProjectAsync(
        Guid projectId,
        CancellationToken cancellationToken)
    {
        var actor = await RequireUserAsync(cancellationToken).ConfigureAwait(false);
        var project = await _projects.GetByIdAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (project is null)
        {
            throw new NotFoundAppException("Project was not found.");
        }

        var membership = await _projects.GetMemberAsync(
            new ProjectMemberKey(project.Id, actor.Id),
            cancellationToken).ConfigureAwait(false);
        if (!project.IsDeleted)
        {
            if (!ProjectPermissions.CanViewProject(new ProjectAccessCheck(actor, membership)))
            {
                throw new NotFoundAppException("Project was not found.");
            }

            throw new ConflictAppException("Project is not deleted.");
        }

        if (membership is null && !actor.IsSystemAdmin)
        {
            throw new NotFoundAppException("Project was not found.");
        }

        if (!ProjectPermissions.CanRestoreProject(new ProjectAccessCheck(actor, membership)))
        {
            throw new ForbiddenAppException();
        }

        return new ProjectAccessContext(actor, project, membership);
    }
}

/// <summary>
/// Caller, project, and optional membership for an authorized project operation.
/// </summary>
/// <param name="Actor"><see cref="User"/>.</param>
/// <param name="Project"><see cref="Project"/>.</param>
/// <param name="Membership"><see cref="ProjectMember"/>.</param>
public sealed record ProjectAccessContext(User Actor, Project Project, ProjectMember? Membership);

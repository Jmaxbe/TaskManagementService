using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Persistence operations for projects and memberships.
/// </summary>
public interface IProjectRepository
{
    /// <summary>
    /// Loads a project by identifier, including soft-deleted rows.
    /// </summary>
    /// <param name="id">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The project, or <see langword="null"/>.</returns>
    Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Loads projects by identifier, including soft-deleted rows.
    /// </summary>
    /// <param name="ids">Project identifiers.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Matching projects.</returns>
    Task<IReadOnlyList<Project>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// Loads memberships of one user in the given projects.
    /// </summary>
    /// <param name="query"><see cref="UserProjectMembershipQuery"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Matching memberships.</returns>
    Task<IReadOnlyList<ProjectMember>> ListMembersForUserAsync(
        UserProjectMembershipQuery query,
        CancellationToken cancellationToken);

    /// <summary>
    /// Loads a live project by case-insensitive name.
    /// </summary>
    /// <param name="nameNormalized">Normalized project name.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The live project, or <see langword="null"/>.</returns>
    Task<Project?> GetLiveByNormalizedNameAsync(string nameNormalized, CancellationToken cancellationToken);

    /// <summary>
    /// Lists live projects. When <paramref name="memberUserId"/> is set, only memberships of that user are returned.
    /// </summary>
    /// <param name="memberUserId">Optional member filter. <see langword="null"/> returns every live project.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Live projects ordered by name.</returns>
    Task<IReadOnlyList<Project>> ListLiveAsync(Guid? memberUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a project.
    /// </summary>
    /// <param name="project"><see cref="Project"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the project is tracked.</returns>
    Task AddAsync(Project project, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a membership.
    /// </summary>
    /// <param name="key"><see cref="ProjectMemberKey"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The membership, or <see langword="null"/>.</returns>
    Task<ProjectMember?> GetMemberAsync(ProjectMemberKey key, CancellationToken cancellationToken);

    /// <summary>
    /// Lists memberships of a project.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Memberships.</returns>
    Task<IReadOnlyList<ProjectMember>> ListMembersAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a membership.
    /// </summary>
    /// <param name="member"><see cref="ProjectMember"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the membership is tracked.</returns>
    Task AddMemberAsync(ProjectMember member, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a membership.
    /// </summary>
    /// <param name="member"><see cref="ProjectMember"/>.</param>
    void RemoveMember(ProjectMember member);
}

/// <summary>
/// Composite membership key.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="UserId">User identifier.</param>
public sealed record ProjectMemberKey(Guid ProjectId, Guid UserId);

/// <summary>
/// User membership lookup across projects.
/// </summary>
/// <param name="UserId">User identifier.</param>
/// <param name="ProjectIds">Project identifiers.</param>
public sealed record UserProjectMembershipQuery(Guid UserId, IReadOnlyList<Guid> ProjectIds);

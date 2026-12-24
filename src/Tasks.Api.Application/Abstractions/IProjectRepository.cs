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
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The project, or <see langword="null"/>.</returns>
    Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a live project by case-insensitive name.
    /// </summary>
    /// <param name="nameNormalized">Normalized project name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The live project, or <see langword="null"/>.</returns>
    Task<Project?> GetLiveByNormalizedNameAsync(string nameNormalized, CancellationToken cancellationToken);

    /// <summary>
    /// Lists live projects. When <paramref name="memberUserId"/> is set, only memberships of that user are returned.
    /// </summary>
    /// <param name="memberUserId">Optional member filter. <see langword="null"/> returns every live project.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Live projects ordered by name.</returns>
    Task<IReadOnlyList<Project>> ListLiveAsync(Guid? memberUserId, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a project.
    /// </summary>
    /// <param name="project">Project to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the project is tracked.</returns>
    Task AddAsync(Project project, CancellationToken cancellationToken);

    /// <summary>
    /// Loads a membership.
    /// </summary>
    /// <param name="key">Project and user identifiers.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The membership, or <see langword="null"/>.</returns>
    Task<ProjectMember?> GetMemberAsync(ProjectMemberKey key, CancellationToken cancellationToken);

    /// <summary>
    /// Lists memberships of a project.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Memberships.</returns>
    Task<IReadOnlyList<ProjectMember>> ListMembersAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a membership.
    /// </summary>
    /// <param name="member">Membership to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the membership is tracked.</returns>
    Task AddMemberAsync(ProjectMember member, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a membership.
    /// </summary>
    /// <param name="member">Membership to remove.</param>
    void RemoveMember(ProjectMember member);
}

/// <summary>
/// Composite membership key.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="UserId">User identifier.</param>
public sealed record ProjectMemberKey(Guid ProjectId, Guid UserId);

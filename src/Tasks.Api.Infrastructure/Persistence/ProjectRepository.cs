using Microsoft.EntityFrameworkCore;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="IProjectRepository"/>.
/// </summary>
public sealed class ProjectRepository : IProjectRepository
{
    private readonly TasksDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectRepository"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    public ProjectRepository(TasksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Project>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return [];
        }

        return await _dbContext.Projects
            .AsNoTracking()
            .Where(project => ids.Contains(project.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProjectMember>> ListMembersForUserAsync(
        UserProjectMembershipQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(query.ProjectIds);
        if (query.ProjectIds.Count == 0)
        {
            return [];
        }

        return await _dbContext.ProjectMembers
            .AsNoTracking()
            .Where(member => member.UserId == query.UserId && query.ProjectIds.Contains(member.ProjectId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<Project?> GetLiveByNormalizedNameAsync(string nameNormalized, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nameNormalized);
        return _dbContext.Projects.FirstOrDefaultAsync(
            project => project.DeletedAt == null && project.NameNormalized == nameNormalized,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Project>> ListLiveAsync(Guid? memberUserId, CancellationToken cancellationToken)
    {
        var query = _dbContext.Projects.AsNoTracking().Where(project => project.DeletedAt == null);
        if (memberUserId is not null)
        {
            query = query.Where(project => project.Members.Any(member => member.UserId == memberUserId.Value));
        }

        return await query
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddAsync(Project project, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        await _dbContext.Projects.AddAsync(project, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<ProjectMember?> GetMemberAsync(ProjectMemberKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _dbContext.ProjectMembers.FirstOrDefaultAsync(
            member => member.ProjectId == key.ProjectId && member.UserId == key.UserId,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProjectMember>> ListMembersAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return await _dbContext.ProjectMembers
            .AsNoTracking()
            .Where(member => member.ProjectId == projectId)
            .OrderBy(member => member.Role)
            .ThenBy(member => member.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddMemberAsync(ProjectMember member, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(member);
        await _dbContext.ProjectMembers.AddAsync(member, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void RemoveMember(ProjectMember member)
    {
        ArgumentNullException.ThrowIfNull(member);
        _dbContext.ProjectMembers.Remove(member);
    }
}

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
    public async Task<IEnumerable<Project>> ListByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var idSet = ids as ICollection<Guid> ?? ids.ToList();
        if (idSet.Count == 0)
        {
            return [];
        }

        return await _dbContext.Projects
            .AsNoTracking()
            .Where(project => idSet.Contains(project.Id))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IEnumerable<ProjectMember>> ListMembersForUserAsync(
        UserProjectMembershipQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(query.ProjectIds);
        var projectIds = query.ProjectIds as ICollection<Guid> ?? query.ProjectIds.ToList();
        if (projectIds.Count == 0)
        {
            return [];
        }

        return await _dbContext.ProjectMembers
            .AsNoTracking()
            .Where(member => member.UserId == query.UserId && projectIds.Contains(member.ProjectId))
            .ToListAsync(cancellationToken);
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
    public async Task<IEnumerable<Project>> ListLiveAsync(Guid? memberUserId, CancellationToken cancellationToken)
    {
        var query = _dbContext.Projects.AsNoTracking().Where(project => project.DeletedAt == null);
        if (memberUserId is not null)
        {
            query = query.Where(project => project.Members.Any(member => member.UserId == memberUserId.Value));
        }

        return await query
            .OrderBy(project => project.Name)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(Project project, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(project);
        await _dbContext.Projects.AddAsync(project, cancellationToken);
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
    public async Task<IEnumerable<ProjectMember>> ListMembersAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return await _dbContext.ProjectMembers
            .AsNoTracking()
            .Where(member => member.ProjectId == projectId)
            .OrderBy(member => member.Role)
            .ThenBy(member => member.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddMemberAsync(ProjectMember member, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(member);
        await _dbContext.ProjectMembers.AddAsync(member, cancellationToken);
    }

    /// <inheritdoc />
    public void RemoveMember(ProjectMember member)
    {
        ArgumentNullException.ThrowIfNull(member);
        _dbContext.ProjectMembers.Remove(member);
    }
}

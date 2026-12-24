using Microsoft.EntityFrameworkCore;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Users;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="IUserRepository"/>.
/// </summary>
public sealed class UserRepository : IUserRepository
{
    private readonly TasksDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserRepository"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    public UserRepository(TasksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.Users.FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        var normalized = email.Trim().ToLowerInvariant();
        return _dbContext.Users.FirstOrDefaultAsync(
            user => user.Email.ToLower() == normalized,
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> AnySystemAdminAsync(CancellationToken cancellationToken)
    {
        return _dbContext.Users.AnyAsync(user => user.IsSystemAdmin, cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountActiveSystemAdminsAsync(CancellationToken cancellationToken)
    {
        return _dbContext.Users.CountAsync(user => user.IsSystemAdmin && user.IsActive, cancellationToken);
    }

    /// <inheritdoc />
    public void Remove(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        _dbContext.Users.Remove(user);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> SuggestAsync(UserSuggestQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var term = query.Term.ToLowerInvariant();
        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => user.IsActive)
            .Where(user =>
                user.Email.ToLower().Contains(term)
                || user.LastName.ToLower().Contains(term)
                || user.FirstName.ToLower().Contains(term)
                || (user.MiddleName != null && user.MiddleName.ToLower().Contains(term)))
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .Take(query.Limit)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        await _dbContext.Users.AddAsync(user, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<User>> ListByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return [];
        }

        return await _dbContext.Users
            .AsNoTracking()
            .Where(user => ids.Contains(user.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}

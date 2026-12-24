using Microsoft.EntityFrameworkCore;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="IIdempotencyKeyRepository"/>.
/// </summary>
public sealed class IdempotencyKeyRepository : IIdempotencyKeyRepository
{
    private readonly TasksDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="IdempotencyKeyRepository"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    public IdempotencyKeyRepository(TasksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<IdempotencyKey?> GetAsync(IdempotencyKeyLookup lookup, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        return _dbContext.IdempotencyKeys.FirstOrDefaultAsync(
            item => item.UserId == lookup.UserId && item.Key == lookup.Key,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(IdempotencyKey key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        await _dbContext.IdempotencyKeys.AddAsync(key, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Remove(IdempotencyKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        _dbContext.IdempotencyKeys.Remove(key);
    }

    /// <inheritdoc />
    public async Task<int> RemoveExpiredAsync(DateTimeOffset utcNow, CancellationToken cancellationToken)
    {
        var expired = await _dbContext.IdempotencyKeys
            .Where(item => item.ExpiresAt <= utcNow)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        if (expired.Count == 0)
        {
            return 0;
        }

        _dbContext.IdempotencyKeys.RemoveRange(expired);
        return expired.Count;
    }
}

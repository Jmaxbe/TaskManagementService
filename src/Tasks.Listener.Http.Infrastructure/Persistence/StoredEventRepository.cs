using Microsoft.EntityFrameworkCore;
using Tasks.Listener.Http.Application.Abstractions;
using Tasks.Listener.Http.Domain.Entities;

namespace Tasks.Listener.Http.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="IStoredEventRepository"/>.
/// </summary>
public sealed class StoredEventRepository : IStoredEventRepository
{
    private readonly ListenerHttpDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="StoredEventRepository"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="ListenerHttpDbContext"/>.</param>
    public StoredEventRepository(ListenerHttpDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<StoredEvent?> GetByIdAsync(Guid eventId, CancellationToken cancellationToken)
    {
        return _dbContext.Events.AsNoTracking().FirstOrDefaultAsync(item => item.Id == eventId, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken)
    {
        return _dbContext.Events.AnyAsync(item => item.Id == eventId, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(StoredEvent storedEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(storedEvent);
        await _dbContext.Events.AddAsync(storedEvent, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> ListDistinctTaskIdsAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.Events
            .AsNoTracking()
            .Select(item => item.TaskId)
            .Distinct()
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<StoredEventPage> ListVisiblePageAsync(
        VisibleEventPageQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TaskIds.Count == 0)
        {
            return new StoredEventPage([], 0);
        }

        var filtered = _dbContext.Events.AsNoTracking().Where(item => query.TaskIds.Contains(item.TaskId));
        var total = await filtered.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = await filtered
            .OrderByDescending(item => item.OccurredAt)
            .ThenByDescending(item => item.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return new StoredEventPage(items, total);
    }
}

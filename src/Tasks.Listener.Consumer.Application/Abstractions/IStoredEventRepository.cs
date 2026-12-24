using Tasks.Listener.Consumer.Domain.Entities;

namespace Tasks.Listener.Consumer.Application.Abstractions;

/// <summary>
/// Persistence for stored listener events.
/// </summary>
public interface IStoredEventRepository
{
    /// <summary>
    /// Finds an event by identifier.
    /// </summary>
    /// <param name="eventId">Event identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The stored event, or <see langword="null"/>.</returns>
    Task<StoredEvent?> GetByIdAsync(Guid eventId, CancellationToken cancellationToken);

    /// <summary>
    /// Determines whether an event identifier is already stored.
    /// </summary>
    /// <param name="eventId">Event identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns><see langword="true"/> when the event exists.</returns>
    Task<bool> ExistsAsync(Guid eventId, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a stored event.
    /// </summary>
    /// <param name="storedEvent"><see cref="StoredEvent"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the event is tracked.</returns>
    Task AddAsync(StoredEvent storedEvent, CancellationToken cancellationToken);

    /// <summary>
    /// Lists distinct task identifiers that have stored events.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Distinct task identifiers.</returns>
    Task<IReadOnlyList<Guid>> ListDistinctTaskIdsAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Lists a page of events for the given task identifiers.
    /// </summary>
    /// <param name="query"><see cref="VisibleEventPageQuery"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Page of stored events and total count.</returns>
    Task<StoredEventPage> ListVisiblePageAsync(VisibleEventPageQuery query, CancellationToken cancellationToken);
}

/// <summary>
/// Visible-event page query.
/// </summary>
/// <param name="TaskIds">Visible task identifiers.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
public sealed record VisibleEventPageQuery(IReadOnlyList<Guid> TaskIds, int Page, int PageSize);

/// <summary>
/// Page of stored events.
/// </summary>
/// <param name="Items"><see cref="StoredEvent"/>.</param>
/// <param name="TotalCount">Total matching events.</param>
public sealed record StoredEventPage(IReadOnlyList<StoredEvent> Items, int TotalCount);

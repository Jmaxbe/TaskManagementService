using BuildingBlocks.Contracts;
using Microsoft.Extensions.Logging;
using Tasks.Listener.Consumer.Application.Abstractions;
using Tasks.Listener.Consumer.Application.Exceptions;

namespace Tasks.Listener.Consumer.Application.Events;

/// <summary>
/// Persists incoming events and deduplicates by event identifier.
/// </summary>
public sealed class EventIngestService
{
    private readonly IStoredEventRepository _events;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ILogger<EventIngestService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventIngestService"/> class.
    /// </summary>
    /// <param name="events"><see cref="IStoredEventRepository"/>.</param>
    /// <param name="unitOfWork"><see cref="IUnitOfWork"/>.</param>
    /// <param name="clock"><see cref="IClock"/>.</param>
    /// <param name="logger"><see cref="ILogger{EventIngestService}"/>.</param>
    public EventIngestService(
        IStoredEventRepository events,
        IUnitOfWork unitOfWork,
        IClock clock,
        ILogger<EventIngestService> logger)
    {
        _events = events;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _logger = logger;
    }

    /// <summary>
    /// Stores an event unless the identifier was already persisted.
    /// </summary>
    /// <param name="envelope"><see cref="TaskEventEnvelope"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Whether the event was a duplicate.</returns>
    public async Task<IngestEventResult> IngestAsync(TaskEventEnvelope envelope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(envelope);
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["ProjectId"] = envelope.ProjectId,
            ["TaskId"] = envelope.TaskId,
        }))
        {
            return await IngestCoreAsync(envelope, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<IngestEventResult> IngestCoreAsync(TaskEventEnvelope envelope, CancellationToken cancellationToken)
    {
        if (envelope.EventId == Guid.Empty)
        {
            throw new ValidationListenerException("EventId is required.");
        }

        if (envelope.ContractVersion != TaskEvent.CurrentContractVersion)
        {
            throw new ValidationListenerException("Unsupported contract version.");
        }

        if (await _events.ExistsAsync(envelope.EventId, cancellationToken).ConfigureAwait(false))
        {
            _logger.LogInformation(
                "Duplicate event {EventId} of type {EventType} for task {TaskId} was ignored",
                envelope.EventId,
                envelope.EventType,
                envelope.TaskId);
            return new IngestEventResult(Duplicate: true);
        }

        var stored = EventMappings.ToStored(envelope, _clock.UtcNow);
        await _events.AddAsync(stored, cancellationToken).ConfigureAwait(false);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DuplicateEventException)
        {
            _logger.LogInformation(
                "Duplicate event {EventId} of type {EventType} for task {TaskId} was ignored",
                envelope.EventId,
                envelope.EventType,
                envelope.TaskId);
            return new IngestEventResult(Duplicate: true);
        }

        _logger.LogInformation(
            "Stored event {EventId} of type {EventType} for project {ProjectId} task {TaskId}",
            envelope.EventId,
            envelope.EventType,
            envelope.ProjectId,
            envelope.TaskId);
        return new IngestEventResult(Duplicate: false);
    }
}

/// <summary>
/// Raised when a unique event identifier insert races with another writer.
/// </summary>
public sealed class DuplicateEventException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DuplicateEventException"/> class.
    /// </summary>
    public DuplicateEventException()
        : base("The event identifier is already stored.")
    {
    }
}

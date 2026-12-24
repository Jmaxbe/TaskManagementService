namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Hook for domain events produced by task and comment changes.
/// The events slice replaces the no-op implementation with outbox writes in the same transaction.
/// </summary>
public interface ITaskDomainEventSink
{
    /// <summary>
    /// Records a domain event. The current implementation does not publish or persist the event.
    /// </summary>
    /// <param name="domainEvent">Event to record.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the event is accepted.</returns>
    Task RecordAsync(TaskDomainEvent domainEvent, CancellationToken cancellationToken);
}

/// <summary>
/// Domain event produced by a task or comment change.
/// </summary>
/// <param name="EventId">Unique event identifier.</param>
/// <param name="OccurredAt">UTC timestamp.</param>
/// <param name="ActorUserId">Actor who caused the change.</param>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="TaskId">Task identifier.</param>
/// <param name="EventType">Event type name matching the shared contract.</param>
/// <param name="Payload">Event payload object.</param>
public sealed record TaskDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ActorUserId,
    Guid ProjectId,
    Guid TaskId,
    string EventType,
    object Payload);

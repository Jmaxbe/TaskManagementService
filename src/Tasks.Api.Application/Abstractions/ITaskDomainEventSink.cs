namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Records domain events produced by task and comment changes into the outbox.
/// </summary>
public interface ITaskDomainEventSink
{
    /// <summary>
    /// Records a domain event in the current unit of work so it is committed with the task change.
    /// </summary>
    /// <param name="domainEvent"><see cref="TaskDomainEvent"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the event is accepted.</returns>
    Task RecordAsync(TaskDomainEvent domainEvent, CancellationToken cancellationToken);
}

/// <summary>
/// Domain event produced by a task or comment change.
/// </summary>
/// <param name="EventId"><see cref="Guid"/>.</param>
/// <param name="OccurredAt"><see cref="DateTimeOffset"/>.</param>
/// <param name="ActorUserId"><see cref="Guid"/>.</param>
/// <param name="ProjectId"><see cref="Guid"/>.</param>
/// <param name="TaskId"><see cref="Guid"/>.</param>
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

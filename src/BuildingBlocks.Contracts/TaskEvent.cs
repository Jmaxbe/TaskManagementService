namespace BuildingBlocks.Contracts;

/// <summary>
/// Shared envelope for task and comment events. Current <see cref="ContractVersion"/> is 1.
/// </summary>
/// <typeparam name="TPayload">Event-specific payload type.</typeparam>
/// <param name="EventId">Unique event identifier used for listener deduplication.</param>
/// <param name="OccurredAt">UTC timestamp when the event occurred.</param>
/// <param name="ActorUserId">User who caused the change.</param>
/// <param name="ProjectId">Project that owns the task.</param>
/// <param name="TaskId">Task affected by the event.</param>
/// <param name="EventType">Discriminator for the payload.</param>
/// <param name="Payload">Event-specific data.</param>
/// <param name="ContractVersion">Contract version. Defaults to 1.</param>
public sealed record TaskEvent<TPayload>(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ActorUserId,
    Guid ProjectId,
    Guid TaskId,
    EventType EventType,
    TPayload Payload,
    int ContractVersion = TaskEvent.CurrentContractVersion)
    where TPayload : class;

/// <summary>
/// Constants for the shared event contract.
/// </summary>
public static class TaskEvent
{
    /// <summary>
    /// Current event contract version.
    /// </summary>
    public const int CurrentContractVersion = 1;
}

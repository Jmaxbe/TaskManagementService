using System.Text.Json;

namespace BuildingBlocks.Contracts;

/// <summary>
/// Non-generic event envelope used for transport and persistence.
/// </summary>
/// <param name="EventId">Unique event identifier used for listener deduplication.</param>
/// <param name="OccurredAt">UTC timestamp when the event occurred.</param>
/// <param name="ActorUserId">User who caused the change.</param>
/// <param name="ProjectId">Project that owns the task.</param>
/// <param name="TaskId">Task affected by the event.</param>
/// <param name="EventType">Discriminator for the payload.</param>
/// <param name="Payload">Event-specific data.</param>
/// <param name="ContractVersion">Contract version. Defaults to 1.</param>
public sealed record TaskEventEnvelope(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ActorUserId,
    Guid ProjectId,
    Guid TaskId,
    EventType EventType,
    JsonElement Payload,
    int ContractVersion = TaskEvent.CurrentContractVersion);

using System.Text.Json;

namespace BuildingBlocks.Contracts;

/// <summary>
/// Non-generic event envelope used for transport and persistence.
/// </summary>
/// <param name="EventId"><see cref="Guid"/>.</param>
/// <param name="OccurredAt"><see cref="DateTimeOffset"/>.</param>
/// <param name="ActorUserId"><see cref="Guid"/>.</param>
/// <param name="ProjectId"><see cref="Guid"/>.</param>
/// <param name="TaskId"><see cref="Guid"/>.</param>
/// <param name="EventType"><see cref="EventType"/>.</param>
/// <param name="Payload"><see cref="JsonElement"/>.</param>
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

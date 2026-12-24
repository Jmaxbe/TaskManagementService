namespace BuildingBlocks.Contracts;

/// <summary>
/// Shared envelope for task and comment events. Current <see cref="ContractVersion"/> is 1.
/// </summary>
/// <typeparam name="TPayload">Event-specific payload type.</typeparam>
/// <param name="EventId"><see cref="Guid"/>.</param>
/// <param name="OccurredAt"><see cref="DateTimeOffset"/>.</param>
/// <param name="ActorUserId"><see cref="Guid"/>.</param>
/// <param name="ProjectId"><see cref="Guid"/>.</param>
/// <param name="TaskId"><see cref="Guid"/>.</param>
/// <param name="EventType"><see cref="EventType"/>.</param>
/// <param name="Payload">Event-specific payload.</param>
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

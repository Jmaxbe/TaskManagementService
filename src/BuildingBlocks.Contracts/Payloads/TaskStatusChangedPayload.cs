namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskStatusChanged"/>.
/// </summary>
/// <param name="FromStatusId">Previous status identifier.</param>
/// <param name="ToStatusId">New status identifier.</param>
public sealed record TaskStatusChangedPayload(
    Guid FromStatusId,
    Guid ToStatusId);

namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskStatusChanged"/>.
/// </summary>
/// <param name="FromStatusId"><see cref="Guid"/>.</param>
/// <param name="ToStatusId"><see cref="Guid"/>.</param>
public sealed record TaskStatusChangedPayload(
    Guid FromStatusId,
    Guid ToStatusId);

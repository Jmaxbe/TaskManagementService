namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskRestored"/>.
/// </summary>
/// <param name="RestoredAt"><see cref="DateTimeOffset"/>.</param>
public sealed record TaskRestoredPayload(DateTimeOffset RestoredAt);

namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskRestored"/>.
/// </summary>
/// <param name="RestoredAt">UTC timestamp when the task was restored.</param>
public sealed record TaskRestoredPayload(DateTimeOffset RestoredAt);

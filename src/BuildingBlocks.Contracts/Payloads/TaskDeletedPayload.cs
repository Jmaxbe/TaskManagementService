namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskDeleted"/>.
/// </summary>
/// <param name="DeletedAt">UTC timestamp when the task was soft-deleted.</param>
public sealed record TaskDeletedPayload(DateTimeOffset DeletedAt);

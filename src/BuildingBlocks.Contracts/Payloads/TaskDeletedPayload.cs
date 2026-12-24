namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskDeleted"/>.
/// </summary>
/// <param name="DeletedAt"><see cref="DateTimeOffset"/>.</param>
public sealed record TaskDeletedPayload(DateTimeOffset DeletedAt);

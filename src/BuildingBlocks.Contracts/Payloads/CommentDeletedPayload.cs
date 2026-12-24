namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.CommentDeleted"/>.
/// </summary>
/// <param name="CommentId"><see cref="Guid"/>.</param>
/// <param name="DeletedAt"><see cref="DateTimeOffset"/>.</param>
public sealed record CommentDeletedPayload(
    Guid CommentId,
    DateTimeOffset DeletedAt);

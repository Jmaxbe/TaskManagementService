namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.CommentUpdated"/>.
/// </summary>
/// <param name="CommentId"><see cref="Guid"/>.</param>
/// <param name="Body">Updated comment body.</param>
public sealed record CommentUpdatedPayload(
    Guid CommentId,
    string Body);

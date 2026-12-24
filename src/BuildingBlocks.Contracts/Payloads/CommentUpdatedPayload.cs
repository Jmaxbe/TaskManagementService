namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.CommentUpdated"/>.
/// </summary>
/// <param name="CommentId">Comment identifier.</param>
/// <param name="Body">Updated comment body.</param>
public sealed record CommentUpdatedPayload(
    Guid CommentId,
    string Body);

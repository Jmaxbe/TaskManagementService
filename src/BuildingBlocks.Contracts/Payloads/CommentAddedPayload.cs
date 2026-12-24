namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.CommentAdded"/>.
/// </summary>
/// <param name="CommentId">Comment identifier.</param>
/// <param name="AuthorId">Comment author identifier.</param>
/// <param name="Body">Comment body.</param>
public sealed record CommentAddedPayload(
    Guid CommentId,
    Guid AuthorId,
    string Body);

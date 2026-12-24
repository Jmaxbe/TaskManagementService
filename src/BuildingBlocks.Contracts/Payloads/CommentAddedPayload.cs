namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.CommentAdded"/>.
/// </summary>
/// <param name="CommentId"><see cref="Guid"/>.</param>
/// <param name="AuthorId"><see cref="Guid"/>.</param>
/// <param name="Body">Comment body.</param>
public sealed record CommentAddedPayload(
    Guid CommentId,
    Guid AuthorId,
    string Body);

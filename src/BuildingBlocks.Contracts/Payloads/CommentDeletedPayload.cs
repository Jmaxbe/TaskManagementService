namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.CommentDeleted"/>.
/// </summary>
/// <param name="CommentId">Comment identifier.</param>
/// <param name="DeletedAt">UTC timestamp when the comment was soft-deleted.</param>
public sealed record CommentDeletedPayload(
    Guid CommentId,
    DateTimeOffset DeletedAt);

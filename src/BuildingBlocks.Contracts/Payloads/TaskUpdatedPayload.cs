namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskUpdated"/>.
/// </summary>
/// <param name="Title">Updated task title.</param>
/// <param name="Description">Updated task description.</param>
/// <param name="TypeId">Updated task type identifier.</param>
/// <param name="PreviousAssigneeId">Assignee before the update, if any.</param>
/// <param name="AssigneeId">Assignee after the update, if any.</param>
/// <param name="CoAuthorIds">Coauthor user identifiers after the update.</param>
/// <param name="WatcherIds">Watcher user identifiers after the update.</param>
public sealed record TaskUpdatedPayload(
    string Title,
    string? Description,
    Guid TypeId,
    Guid? PreviousAssigneeId,
    Guid? AssigneeId,
    IReadOnlyList<Guid> CoAuthorIds,
    IReadOnlyList<Guid> WatcherIds);

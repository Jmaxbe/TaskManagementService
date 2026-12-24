namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskUpdated"/>.
/// </summary>
/// <param name="Title">Updated task title.</param>
/// <param name="Description">Updated task description.</param>
/// <param name="TypeId"><see cref="Guid"/>.</param>
/// <param name="PreviousAssigneeId"><see cref="Guid"/>.</param>
/// <param name="AssigneeId"><see cref="Guid"/>.</param>
/// <param name="CoAuthorIds"><see cref="Guid"/>.</param>
/// <param name="WatcherIds"><see cref="Guid"/>.</param>
public sealed record TaskUpdatedPayload(
    string Title,
    string? Description,
    Guid TypeId,
    Guid? PreviousAssigneeId,
    Guid? AssigneeId,
    IReadOnlyList<Guid> CoAuthorIds,
    IReadOnlyList<Guid> WatcherIds);

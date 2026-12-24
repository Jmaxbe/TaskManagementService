namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskCreated"/>.
/// </summary>
/// <param name="Title">Task title.</param>
/// <param name="Description">Task description.</param>
/// <param name="TypeId">Task type identifier.</param>
/// <param name="StatusId">Initial status identifier.</param>
/// <param name="ReporterId">User who created the task.</param>
/// <param name="AssigneeId">Optional assignee identifier.</param>
/// <param name="CoAuthorIds">Coauthor user identifiers.</param>
/// <param name="WatcherIds">Watcher user identifiers.</param>
public sealed record TaskCreatedPayload(
    string Title,
    string? Description,
    Guid TypeId,
    Guid StatusId,
    Guid ReporterId,
    Guid? AssigneeId,
    IReadOnlyList<Guid> CoAuthorIds,
    IReadOnlyList<Guid> WatcherIds);

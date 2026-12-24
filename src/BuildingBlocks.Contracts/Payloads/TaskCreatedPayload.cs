namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskCreated"/>.
/// </summary>
/// <param name="Title">Task title.</param>
/// <param name="Description">Task description.</param>
/// <param name="TypeId"><see cref="Guid"/>.</param>
/// <param name="StatusId"><see cref="Guid"/>.</param>
/// <param name="ReporterId"><see cref="Guid"/>.</param>
/// <param name="AssigneeId"><see cref="Guid"/>.</param>
/// <param name="CoAuthorIds"><see cref="Guid"/>.</param>
/// <param name="WatcherIds"><see cref="Guid"/>.</param>
public sealed record TaskCreatedPayload(
    string Title,
    string? Description,
    Guid TypeId,
    Guid StatusId,
    Guid ReporterId,
    Guid? AssigneeId,
    IReadOnlyList<Guid> CoAuthorIds,
    IReadOnlyList<Guid> WatcherIds);

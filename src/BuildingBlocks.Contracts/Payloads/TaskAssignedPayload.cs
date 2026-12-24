namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskAssigned"/>.
/// </summary>
/// <param name="PreviousAssigneeId">Assignee before the change, if any.</param>
/// <param name="AssigneeId">Assignee after the change, if any.</param>
public sealed record TaskAssignedPayload(
    Guid? PreviousAssigneeId,
    Guid? AssigneeId);

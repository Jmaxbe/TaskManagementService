namespace BuildingBlocks.Contracts.Payloads;

/// <summary>
/// Payload for <see cref="EventType.TaskAssigned"/>.
/// </summary>
/// <param name="PreviousAssigneeId"><see cref="Guid"/>.</param>
/// <param name="AssigneeId"><see cref="Guid"/>.</param>
public sealed record TaskAssignedPayload(
    Guid? PreviousAssigneeId,
    Guid? AssigneeId);

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Request to resolve which task identifiers the caller may currently access.
/// </summary>
/// <param name="TaskIds">Task identifiers to check.</param>
public sealed record TaskVisibilityRequest(IReadOnlyList<Guid> TaskIds);

/// <summary>
/// Task identifiers the caller may currently access.
/// </summary>
/// <param name="VisibleTaskIds">Visible task identifiers.</param>
public sealed record TaskVisibilityResponse(IReadOnlyList<Guid> VisibleTaskIds);

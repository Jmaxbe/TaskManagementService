namespace Tasks.Api.Domain.Tasks;

/// <summary>
/// Selects the compact-list display user: assignee when set, otherwise reporter.
/// </summary>
public static class TaskDisplayUser
{
    /// <summary>
    /// Returns the user identifier shown on a compact task list item.
    /// </summary>
    /// <param name="people">Assignee and reporter identifiers.</param>
    /// <returns>Assignee identifier when present; otherwise the reporter identifier.</returns>
    public static Guid SelectUserId(TaskDisplayPeople people)
    {
        ArgumentNullException.ThrowIfNull(people);
        return people.AssigneeId ?? people.ReporterId;
    }
}

/// <summary>
/// Assignee and reporter identifiers used to pick the display user.
/// </summary>
/// <param name="AssigneeId">Optional assignee identifier.</param>
/// <param name="ReporterId">Reporter identifier.</param>
public sealed record TaskDisplayPeople(Guid? AssigneeId, Guid ReporterId);

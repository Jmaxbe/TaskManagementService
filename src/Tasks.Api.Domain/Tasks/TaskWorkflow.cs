using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Domain.Tasks;

/// <summary>
/// Status transition helpers for a task type workflow.
/// </summary>
public static class TaskWorkflow
{
    /// <summary>
    /// Determines whether a transition from the current status to the target is allowed.
    /// </summary>
    /// <param name="request"><see cref="TaskTransitionCheck"/>.</param>
    /// <returns><see langword="true"/> when the transition exists.</returns>
    public static bool IsTransitionAllowed(TaskTransitionCheck request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Transitions);
        if (request.FromStatusId == request.ToStatusId)
        {
            return false;
        }

        return request.Transitions.Any(transition =>
            transition.FromStatusId == request.FromStatusId && transition.ToStatusId == request.ToStatusId);
    }

    /// <summary>
    /// Returns statuses reachable from the current status.
    /// </summary>
    /// <param name="request"><see cref="TaskNextStatusQuery"/>.</param>
    /// <returns>Allowed next statuses ordered by display order.</returns>
    public static IReadOnlyList<TaskTypeStatus> AllowedNextStatuses(TaskNextStatusQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Statuses);
        ArgumentNullException.ThrowIfNull(request.Transitions);
        var nextIds = request.Transitions
            .Where(transition => transition.FromStatusId == request.FromStatusId)
            .Select(transition => transition.ToStatusId)
            .ToHashSet();
        return request.Statuses
            .Where(status => nextIds.Contains(status.StatusId))
            .OrderBy(status => status.Order)
            .ThenBy(status => status.Name)
            .ToList();
    }

    /// <summary>
    /// Finds the initial status of a type.
    /// </summary>
    /// <param name="statuses"><see cref="TaskTypeStatus"/>.</param>
    /// <returns>The initial status.</returns>
    public static TaskTypeStatus RequireInitialStatus(IEnumerable<TaskTypeStatus> statuses)
    {
        ArgumentNullException.ThrowIfNull(statuses);
        return statuses.FirstOrDefault(status => status.IsInitial)
            ?? throw new InvalidOperationException("The task type has no initial status.");
    }

    /// <summary>
    /// Maps a status onto another type by name, used when a task type changes.
    /// </summary>
    /// <param name="request"><see cref="TaskStatusNameQuery"/>.</param>
    /// <returns>The matching status, or <see langword="null"/>.</returns>
    public static TaskTypeStatus? FindStatusByName(TaskStatusNameQuery request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Statuses);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.StatusName);
        return request.Statuses.FirstOrDefault(status =>
            string.Equals(status.Name, request.StatusName, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Transition check against a type workflow.
/// </summary>
/// <param name="Transitions"><see cref="TaskTypeTransition"/>.</param>
/// <param name="FromStatusId">Current status identifier.</param>
/// <param name="ToStatusId">Requested status identifier.</param>
public sealed record TaskTransitionCheck(
    IReadOnlyCollection<TaskTypeTransition> Transitions,
    Guid FromStatusId,
    Guid ToStatusId);

/// <summary>
/// Query for statuses reachable from the current status.
/// </summary>
/// <param name="Statuses"><see cref="TaskTypeStatus"/>.</param>
/// <param name="Transitions"><see cref="TaskTypeTransition"/>.</param>
/// <param name="FromStatusId">Current status identifier.</param>
public sealed record TaskNextStatusQuery(
    IReadOnlyCollection<TaskTypeStatus> Statuses,
    IReadOnlyCollection<TaskTypeTransition> Transitions,
    Guid FromStatusId);

/// <summary>
/// Status lookup by name on a type.
/// </summary>
/// <param name="Statuses"><see cref="TaskTypeStatus"/>.</param>
/// <param name="StatusName">Status name to match.</param>
public sealed record TaskStatusNameQuery(IReadOnlyCollection<TaskTypeStatus> Statuses, string StatusName);

using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Domain.Projects;

/// <summary>
/// Global default statuses and transitions copied into a task type on create.
/// Later template changes do not rewrite live types.
/// </summary>
public static class DefaultWorkflow
{
    /// <summary>
    /// Default initial status name.
    /// </summary>
    public const string NewStatusName = "New";

    /// <summary>
    /// Default in-progress status name.
    /// </summary>
    public const string InProgressStatusName = "InProgress";

    /// <summary>
    /// Default final status name.
    /// </summary>
    public const string DoneStatusName = "Done";

    /// <summary>
    /// Copies default statuses and transitions into the given task type.
    /// </summary>
    /// <param name="taskTypeId">Target type identifier.</param>
    /// <returns>Copied statuses and transitions with new status identifiers.</returns>
    public static CopiedWorkflow CopyTo(Guid taskTypeId)
    {
        var newStatusId = Guid.NewGuid();
        var inProgressStatusId = Guid.NewGuid();
        var doneStatusId = Guid.NewGuid();

        var statuses = new[]
        {
            Status(new DefaultWorkflowStatus(taskTypeId, newStatusId, NewStatusName, 0, IsInitial: true, IsFinal: false)),
            Status(new DefaultWorkflowStatus(taskTypeId, inProgressStatusId, InProgressStatusName, 1, IsInitial: false, IsFinal: false)),
            Status(new DefaultWorkflowStatus(taskTypeId, doneStatusId, DoneStatusName, 2, IsInitial: false, IsFinal: true)),
        };

        var transitions = new[]
        {
            Transition(new DefaultWorkflowEdge(taskTypeId, newStatusId, inProgressStatusId)),
            Transition(new DefaultWorkflowEdge(taskTypeId, inProgressStatusId, newStatusId)),
            Transition(new DefaultWorkflowEdge(taskTypeId, inProgressStatusId, doneStatusId)),
            Transition(new DefaultWorkflowEdge(taskTypeId, doneStatusId, inProgressStatusId)),
        };

        return new CopiedWorkflow(statuses, transitions);
    }

    private static TaskTypeStatus Status(DefaultWorkflowStatus spec)
    {
        return new TaskTypeStatus
        {
            TaskTypeId = spec.TaskTypeId,
            StatusId = spec.StatusId,
            Name = spec.Name,
            NameNormalized = TaskTypeNameRules.Normalize(spec.Name),
            Order = spec.Order,
            IsInitial = spec.IsInitial,
            IsFinal = spec.IsFinal,
        };
    }

    private static TaskTypeTransition Transition(DefaultWorkflowEdge edge)
    {
        return new TaskTypeTransition
        {
            TaskTypeId = edge.TaskTypeId,
            FromStatusId = edge.FromStatusId,
            ToStatusId = edge.ToStatusId,
        };
    }
}

/// <summary>
/// Statuses and transitions copied from the global default workflow.
/// </summary>
/// <param name="Statuses"><see cref="TaskTypeStatus"/>.</param>
/// <param name="Transitions"><see cref="TaskTypeTransition"/>.</param>
public sealed record CopiedWorkflow(
    IReadOnlyList<TaskTypeStatus> Statuses,
    IReadOnlyList<TaskTypeTransition> Transitions);

/// <summary>
/// Default transition edge copied into a task type.
/// </summary>
/// <param name="TaskTypeId">Target type identifier.</param>
/// <param name="FromStatusId">Source status identifier.</param>
/// <param name="ToStatusId">Destination status identifier.</param>
internal sealed record DefaultWorkflowEdge(Guid TaskTypeId, Guid FromStatusId, Guid ToStatusId);

/// <summary>
/// Default status copied into a task type.
/// </summary>
/// <param name="TaskTypeId">Target type identifier.</param>
/// <param name="StatusId">Status identifier.</param>
/// <param name="Name">Status name.</param>
/// <param name="Order">Display order.</param>
/// <param name="IsInitial">Whether the status is initial.</param>
/// <param name="IsFinal">Whether the status is final.</param>
internal sealed record DefaultWorkflowStatus(
    Guid TaskTypeId,
    Guid StatusId,
    string Name,
    int Order,
    bool IsInitial,
    bool IsFinal);

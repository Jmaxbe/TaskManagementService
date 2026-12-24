namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Allowed status change for a task type. Stored relationally, not as JSON.
/// </summary>
public sealed class TaskTypeTransition
{
    /// <summary>
    /// Gets or sets the owning task type identifier.
    /// </summary>
    public Guid TaskTypeId { get; set; }

    /// <summary>
    /// Gets or sets the source status identifier.
    /// </summary>
    public Guid FromStatusId { get; set; }

    /// <summary>
    /// Gets or sets the destination status identifier.
    /// </summary>
    public Guid ToStatusId { get; set; }

    /// <summary>
    /// Gets or sets the owning task type.
    /// </summary>
    public TaskType TaskType { get; set; } = null!;
}

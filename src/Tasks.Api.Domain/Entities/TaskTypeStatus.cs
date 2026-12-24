namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Status belonging to a project task type. Stored relationally, not as JSON.
/// </summary>
public sealed class TaskTypeStatus
{
    /// <summary>
    /// Gets or sets the owning task type identifier.
    /// </summary>
    public Guid TaskTypeId { get; set; }

    /// <summary>
    /// Gets or sets the status identifier within the type.
    /// </summary>
    public Guid StatusId { get; set; }

    /// <summary>
    /// Gets or sets the status name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the case-insensitive uniqueness key for <see cref="Name"/> within the type.
    /// </summary>
    public string NameNormalized { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the display order.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new tasks start in this status.
    /// </summary>
    public bool IsInitial { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this status is a final status.
    /// </summary>
    public bool IsFinal { get; set; }

    /// <summary>
    /// Gets or sets the owning task type.
    /// </summary>
    public TaskType TaskType { get; set; } = null!;
}

namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Project-scoped task type with its own statuses and transitions.
/// </summary>
public sealed class TaskType
{
    /// <summary>
    /// Gets or sets the type identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the owning project identifier.
    /// </summary>
    public Guid ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the type name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the case-insensitive uniqueness key for <see cref="Name"/> within the project.
    /// </summary>
    public string NameNormalized { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the type can be used for new tasks.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC last-update timestamp.
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Gets or sets the owning project.
    /// </summary>
    public Project Project { get; set; } = null!;

    /// <summary>
    /// Gets statuses copied into this type.
    /// </summary>
    public ICollection<TaskTypeStatus> Statuses { get; } = new List<TaskTypeStatus>();

    /// <summary>
    /// Gets allowed transitions for this type.
    /// </summary>
    public ICollection<TaskTypeTransition> Transitions { get; } = new List<TaskTypeTransition>();
}

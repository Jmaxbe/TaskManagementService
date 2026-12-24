namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Watcher membership on a task. Watchers are read-only.
/// </summary>
public sealed class TaskWatcher
{
    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    public Guid TaskId { get; set; }

    /// <summary>
    /// Gets or sets the watcher user identifier.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp when the watcher was added.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the task.
    /// </summary>
    public TaskItem Task { get; set; } = null!;

    /// <summary>
    /// Gets or sets the watcher user.
    /// </summary>
    public User User { get; set; } = null!;
}

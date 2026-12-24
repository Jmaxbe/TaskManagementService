namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Coauthor membership on a task.
/// </summary>
public sealed class TaskCoAuthor
{
    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    public Guid TaskId { get; set; }

    /// <summary>
    /// Gets or sets the coauthor user identifier.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp when the coauthor was added.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the task.
    /// </summary>
    public TaskItem Task { get; set; } = null!;

    /// <summary>
    /// Gets or sets the coauthor user.
    /// </summary>
    public User User { get; set; } = null!;
}

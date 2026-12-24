namespace Tasks.Api.Domain.Entities;

/// <summary>
/// A project task. Named <see cref="TaskItem"/> to avoid colliding with <see cref="System.Threading.Tasks.Task"/>.
/// </summary>
public sealed class TaskItem
{
    /// <summary>
    /// Gets or sets the task identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the owning project identifier.
    /// </summary>
    public Guid ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the task type identifier.
    /// </summary>
    public Guid TypeId { get; set; }

    /// <summary>
    /// Gets or sets the current status identifier within the type.
    /// </summary>
    public Guid StatusId { get; set; }

    /// <summary>
    /// Gets or sets the title.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the optional description.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the reporter (creator) identifier.
    /// </summary>
    public Guid ReporterId { get; set; }

    /// <summary>
    /// Gets or sets the optional assignee identifier.
    /// </summary>
    public Guid? AssigneeId { get; set; }

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC last-update timestamp.
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC soft-delete timestamp.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>
    /// Gets or sets the owning project.
    /// </summary>
    public Project Project { get; set; } = null!;

    /// <summary>
    /// Gets or sets the task type.
    /// </summary>
    public TaskType Type { get; set; } = null!;

    /// <summary>
    /// Gets or sets the reporter user.
    /// </summary>
    public User Reporter { get; set; } = null!;

    /// <summary>
    /// Gets or sets the assignee user, if any.
    /// </summary>
    public User? Assignee { get; set; }

    /// <summary>
    /// Gets coauthors of this task.
    /// </summary>
    public ICollection<TaskCoAuthor> CoAuthors { get; } = new List<TaskCoAuthor>();

    /// <summary>
    /// Gets watchers of this task.
    /// </summary>
    public ICollection<TaskWatcher> Watchers { get; } = new List<TaskWatcher>();

    /// <summary>
    /// Gets comments on this task.
    /// </summary>
    public ICollection<Comment> Comments { get; } = new List<Comment>();

    /// <summary>
    /// Gets a value indicating whether the task is soft-deleted.
    /// </summary>
    public bool IsDeleted => DeletedAt is not null;
}

namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Comment on a task. Soft-deleted comments stay in the database.
/// </summary>
public sealed class Comment
{
    /// <summary>
    /// Gets or sets the comment identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the owning task identifier.
    /// </summary>
    public Guid TaskId { get; set; }

    /// <summary>
    /// Gets or sets the author identifier.
    /// </summary>
    public Guid AuthorId { get; set; }

    /// <summary>
    /// Gets or sets the comment body.
    /// </summary>
    public string Body { get; set; } = string.Empty;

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
    /// Gets or sets the owning task.
    /// </summary>
    public TaskItem Task { get; set; } = null!;

    /// <summary>
    /// Gets or sets the author user.
    /// </summary>
    public User Author { get; set; } = null!;

    /// <summary>
    /// Gets a value indicating whether the comment is soft-deleted.
    /// </summary>
    public bool IsDeleted => DeletedAt is not null;
}

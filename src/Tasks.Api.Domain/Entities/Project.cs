namespace Tasks.Api.Domain.Entities;

/// <summary>
/// A project that owns members, task types, and later tasks.
/// </summary>
public sealed class Project
{
    /// <summary>
    /// Gets or sets the project identifier.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the case-insensitive uniqueness key for <see cref="Name"/>.
    /// </summary>
    public string NameNormalized { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC last-update timestamp.
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Gets or sets the UTC soft-delete timestamp. Soft-deleted projects hide their tasks.
    /// </summary>
    public DateTimeOffset? DeletedAt { get; set; }

    /// <summary>
    /// Gets project memberships.
    /// </summary>
    public ICollection<ProjectMember> Members { get; } = new List<ProjectMember>();

    /// <summary>
    /// Gets task types that belong to this project.
    /// </summary>
    public ICollection<TaskType> TaskTypes { get; } = new List<TaskType>();

    /// <summary>
    /// Gets a value indicating whether the project is soft-deleted.
    /// </summary>
    public bool IsDeleted => DeletedAt is not null;
}

using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Domain.Entities;

/// <summary>
/// Membership of a user in a project.
/// </summary>
public sealed class ProjectMember
{
    /// <summary>
    /// Gets or sets the project identifier.
    /// </summary>
    public Guid ProjectId { get; set; }

    /// <summary>
    /// Gets or sets the user identifier.
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Gets or sets the project role.
    /// </summary>
    public ProjectRole Role { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp when the membership was created.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the project.
    /// </summary>
    public Project Project { get; set; } = null!;

    /// <summary>
    /// Gets or sets the member user.
    /// </summary>
    public User User { get; set; } = null!;
}

namespace Tasks.Api.Domain.Projects;

/// <summary>
/// Role of a user inside a project.
/// </summary>
public enum ProjectRole
{
    /// <summary>
    /// Single project owner. Can do everything an admin can, plus transfer ownership and delete the project.
    /// </summary>
    Owner = 0,

    /// <summary>
    /// Manages members, types, and workflow. Cannot delete the project.
    /// </summary>
    Admin = 1,

    /// <summary>
    /// Regular project member who can see all tasks.
    /// </summary>
    Member = 2,

    /// <summary>
    /// Read-oriented member with restricted task visibility once tasks exist.
    /// </summary>
    Viewer = 3,
}

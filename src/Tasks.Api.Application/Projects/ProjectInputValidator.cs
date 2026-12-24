using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Application.Projects;

/// <summary>
/// Maps project and workflow input to application validation errors.
/// </summary>
public static class ProjectInputValidator
{
    /// <summary>
    /// Validates a project name.
    /// </summary>
    /// <param name="name">Raw name.</param>
    /// <returns>Trimmed name.</returns>
    public static string RequireProjectName(string? name)
    {
        try
        {
            return ProjectNameRules.RequireValid(name);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("name", exception.Message);
        }
    }

    /// <summary>
    /// Validates a type name.
    /// </summary>
    /// <param name="name">Raw name.</param>
    /// <returns>Trimmed name.</returns>
    public static string RequireTypeName(string? name)
    {
        try
        {
            return TaskTypeNameRules.RequireName(name);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("name", exception.Message);
        }
    }

    /// <summary>
    /// Validates an optional type description.
    /// </summary>
    /// <param name="description">Raw description.</param>
    /// <returns>Trimmed description, or <see langword="null"/>.</returns>
    public static string? OptionalTypeDescription(string? description)
    {
        try
        {
            return TaskTypeNameRules.OptionalDescription(description);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("description", exception.Message);
        }
    }

    /// <summary>
    /// Validates a status name.
    /// </summary>
    /// <param name="name">Raw name.</param>
    /// <returns>Trimmed name.</returns>
    public static string RequireStatusName(string? name)
    {
        try
        {
            return TaskTypeNameRules.RequireStatusName(name);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("name", exception.Message);
        }
    }

    /// <summary>
    /// Parses an assignable member role.
    /// </summary>
    /// <param name="role">Raw role.</param>
    /// <returns>Parsed role.</returns>
    public static ProjectRole RequireAssignableRole(string? role)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            throw new ValidationAppException("role", "Role is required.");
        }

        if (!Enum.TryParse<ProjectRole>(role.Trim(), ignoreCase: true, out var parsed)
            || !ProjectPermissions.IsAssignableMemberRole(parsed))
        {
            throw new ValidationAppException("role", "Role must be Admin, Member, or Viewer.");
        }

        return parsed;
    }
}

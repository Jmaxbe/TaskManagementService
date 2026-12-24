using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Projects;

/// <summary>
/// Manual mapping from project entities to API responses.
/// </summary>
public static class ProjectMappings
{
    /// <summary>
    /// Maps a project to the API response.
    /// </summary>
    /// <param name="project"><see cref="Project"/>.</param>
    /// <returns>Project response.</returns>
    public static ProjectResponse ToProject(Project project)
    {
        ArgumentNullException.ThrowIfNull(project);
        return new ProjectResponse(project.Id, project.Name, project.CreatedAt, project.UpdatedAt);
    }

    /// <summary>
    /// Maps a membership and user to the API response.
    /// </summary>
    /// <param name="source"><see cref="ProjectMemberMap"/>.</param>
    /// <param name="avatarUrls"><see cref="IAvatarUrlBuilder"/>.</param>
    /// <returns>Member response.</returns>
    public static ProjectMemberResponse ToMember(ProjectMemberMap source, IAvatarUrlBuilder avatarUrls)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(source.Member);
        ArgumentNullException.ThrowIfNull(source.User);
        ArgumentNullException.ThrowIfNull(avatarUrls);
        return new ProjectMemberResponse(
            source.User.Id,
            source.User.Email,
            UserDisplayName.Format(source.User),
            avatarUrls.Build(source.User.Id),
            source.Member.Role.ToString());
    }

    /// <summary>
    /// Maps a task type with workflow to the API response.
    /// </summary>
    /// <param name="taskType"><see cref="TaskType"/>.</param>
    /// <returns>Type response.</returns>
    public static TaskTypeResponse ToTaskType(TaskType taskType)
    {
        ArgumentNullException.ThrowIfNull(taskType);
        var statuses = taskType.Statuses
            .OrderBy(status => status.Order)
            .ThenBy(status => status.Name)
            .Select(ToStatus)
            .ToList();
        var transitions = taskType.Transitions
            .OrderBy(transition => transition.FromStatusId)
            .ThenBy(transition => transition.ToStatusId)
            .Select(transition => new TaskTypeTransitionResponse(transition.FromStatusId, transition.ToStatusId))
            .ToList();
        return new TaskTypeResponse(
            taskType.Id,
            taskType.ProjectId,
            taskType.Name,
            taskType.Description,
            taskType.IsActive,
            statuses,
            transitions);
    }

    /// <summary>
    /// Maps a status to the API response.
    /// </summary>
    /// <param name="status"><see cref="TaskTypeStatus"/>.</param>
    /// <returns>Status response.</returns>
    public static TaskTypeStatusResponse ToStatus(TaskTypeStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return new TaskTypeStatusResponse(status.StatusId, status.Name, status.Order, status.IsInitial, status.IsFinal);
    }
}

/// <summary>
/// Membership and user pair used for member mapping.
/// </summary>
/// <param name="Member"><see cref="ProjectMember"/>.</param>
/// <param name="User"><see cref="User"/>.</param>
public sealed record ProjectMemberMap(ProjectMember Member, User User);

using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Tasks;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Manual mapping from task and comment entities to API responses.
/// </summary>
public static class TaskMappings
{
    /// <summary>
    /// Maps a user to a task person response.
    /// </summary>
    /// <param name="user">User entity.</param>
    /// <param name="avatarUrls">Avatar URL builder.</param>
    /// <returns>Person response.</returns>
    public static TaskPersonResponse ToPerson(User user, IAvatarUrlBuilder avatarUrls)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(avatarUrls);
        return new TaskPersonResponse(user.Id, user.Email, UserDisplayName.Format(user), avatarUrls.Build(user.Id));
    }

    /// <summary>
    /// Maps a type status to the API response.
    /// </summary>
    /// <param name="status">Status entity.</param>
    /// <returns>Status response.</returns>
    public static TaskStatusResponse ToStatus(TaskTypeStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);
        return new TaskStatusResponse(status.StatusId, status.Name, status.IsFinal);
    }

    /// <summary>
    /// Maps a compact list item.
    /// </summary>
    /// <param name="source">Task, status, and display user.</param>
    /// <param name="avatarUrls">Avatar URL builder.</param>
    /// <returns>List item.</returns>
    public static TaskListItemResponse ToListItem(TaskListItemMap source, IAvatarUrlBuilder avatarUrls)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(source.Task);
        ArgumentNullException.ThrowIfNull(source.Status);
        ArgumentNullException.ThrowIfNull(source.DisplayUser);
        return new TaskListItemResponse(
            source.Task.Id,
            source.Task.Title,
            ToStatus(source.Status),
            source.Task.CreatedAt,
            source.Task.UpdatedAt,
            ToPerson(source.DisplayUser, avatarUrls));
    }

    /// <summary>
    /// Selects the display user for a compact list item.
    /// </summary>
    /// <param name="task">Task entity.</param>
    /// <returns>Assignee identifier when set; otherwise reporter identifier.</returns>
    public static Guid DisplayUserId(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        return TaskDisplayUser.SelectUserId(new TaskDisplayPeople(task.AssigneeId, task.ReporterId));
    }

    /// <summary>
    /// Maps a comment.
    /// </summary>
    /// <param name="source">Comment, author, and avatar URL builder.</param>
    /// <returns>Comment response.</returns>
    public static CommentResponse ToComment(CommentMap source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(source.Comment);
        ArgumentNullException.ThrowIfNull(source.Author);
        ArgumentNullException.ThrowIfNull(source.AvatarUrls);
        return new CommentResponse(
            source.Comment.Id,
            source.Comment.TaskId,
            ToPerson(source.Author, source.AvatarUrls),
            source.Comment.Body,
            source.Comment.CreatedAt,
            source.Comment.UpdatedAt);
    }
}

/// <summary>
/// Task, status, and display user used for list mapping.
/// </summary>
/// <param name="Task">Task entity.</param>
/// <param name="Status">Current status.</param>
/// <param name="DisplayUser">Display user.</param>
public sealed record TaskListItemMap(TaskItem Task, TaskTypeStatus Status, User DisplayUser);

/// <summary>
/// Comment, author, and avatar URL builder used for comment mapping.
/// </summary>
/// <param name="Comment">Comment entity.</param>
/// <param name="Author">Author user.</param>
/// <param name="AvatarUrls">Avatar URL builder.</param>
public sealed record CommentMap(Comment Comment, User Author, IAvatarUrlBuilder AvatarUrls);

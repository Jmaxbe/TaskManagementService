using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Application.Abstractions;

/// <summary>
/// Persistence operations for task comments.
/// </summary>
public interface ICommentRepository
{
    /// <summary>
    /// Loads a comment by identifier, including soft-deleted rows.
    /// </summary>
    /// <param name="id">Comment identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The comment, or <see langword="null"/>.</returns>
    Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Lists live comments of a task, oldest first.
    /// </summary>
    /// <param name="query">Task and pagination.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Page of comments and total count.</returns>
    Task<CommentListPage> ListLiveAsync(CommentListQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Counts live comments of a task.
    /// </summary>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Live comment count.</returns>
    Task<int> CountLiveAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a comment.
    /// </summary>
    /// <param name="comment">Comment to add.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A task that completes when the comment is tracked.</returns>
    Task AddAsync(Comment comment, CancellationToken cancellationToken);
}

/// <summary>
/// Comment list pagination.
/// </summary>
/// <param name="TaskId">Task identifier.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
public sealed record CommentListQuery(Guid TaskId, int Page, int PageSize);

/// <summary>
/// Page of comments.
/// </summary>
/// <param name="Items">Comments on the current page.</param>
/// <param name="TotalCount">Total live comments.</param>
public sealed record CommentListPage(IReadOnlyList<Comment> Items, int TotalCount);

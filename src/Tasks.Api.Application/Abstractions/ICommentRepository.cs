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
    /// <param name="id"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The comment, or <see langword="null"/>.</returns>
    Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Lists live comments of a task, oldest first.
    /// </summary>
    /// <param name="query"><see cref="CommentListQuery"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Page of comments and total count.</returns>
    Task<CommentListPage> ListLiveAsync(CommentListQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Counts live comments of a task.
    /// </summary>
    /// <param name="taskId"><see cref="Guid"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Live comment count.</returns>
    Task<int> CountLiveAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a comment.
    /// </summary>
    /// <param name="comment"><see cref="Comment"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the comment is tracked.</returns>
    Task AddAsync(Comment comment, CancellationToken cancellationToken);
}

/// <summary>
/// Comment list pagination.
/// </summary>
/// <param name="TaskId"><see cref="Guid"/>.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
public sealed record CommentListQuery(Guid TaskId, int Page, int PageSize);

/// <summary>
/// Page of comments.
/// </summary>
/// <param name="Items"><see cref="Comment"/>.</param>
/// <param name="TotalCount">Total live comments.</param>
public sealed record CommentListPage(IReadOnlyList<Comment> Items, int TotalCount);

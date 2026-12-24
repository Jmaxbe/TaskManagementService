using Microsoft.EntityFrameworkCore;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="ICommentRepository"/>.
/// </summary>
public sealed class CommentRepository : ICommentRepository
{
    private readonly TasksDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentRepository"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    public CommentRepository(TasksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<Comment?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return _dbContext.Comments.FirstOrDefaultAsync(comment => comment.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<CommentListPage> ListLiveAsync(CommentListQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var live = _dbContext.Comments.AsNoTracking().Where(comment => comment.TaskId == query.TaskId && comment.DeletedAt == null);
        var total = await live.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = await live
            .OrderBy(comment => comment.CreatedAt)
            .ThenBy(comment => comment.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return new CommentListPage(items, total);
    }

    /// <inheritdoc />
    public Task<int> CountLiveAsync(Guid taskId, CancellationToken cancellationToken)
    {
        return _dbContext.Comments.CountAsync(
            comment => comment.TaskId == taskId && comment.DeletedAt == null,
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(Comment comment, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(comment);
        await _dbContext.Comments.AddAsync(comment, cancellationToken).ConfigureAwait(false);
    }
}

using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Tasks;

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Lists and mutates task comments.
/// </summary>
public sealed class CommentService
{
    private readonly ICommentRepository _comments;
    private readonly IUserRepository _users;
    private readonly ITaskDomainEventSink _events;
    private readonly IAvatarUrlBuilder _avatarUrls;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly TaskAccessService _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="CommentService"/> class.
    /// </summary>
    public CommentService(
        ICommentRepository comments,
        IUserRepository users,
        ITaskDomainEventSink events,
        IAvatarUrlBuilder avatarUrls,
        IUnitOfWork unitOfWork,
        IClock clock,
        TaskAccessService access)
    {
        _comments = comments;
        _users = users;
        _events = events;
        _avatarUrls = avatarUrls;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _access = access;
    }

    /// <summary>
    /// Lists live comments of a visible task.
    /// </summary>
    /// <param name="query"><see cref="CommentListQueryCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Paginated comments.</returns>
    public async Task<CommentListResponse> ListAsync(CommentListQueryCommand query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(query.Request);
        await _access.RequireVisibleLiveTaskAsync(query.TaskId, cancellationToken);
        var normalized = TaskInputValidator.NormalizeCommentList(query.Request);
        var page = await _comments.ListLiveAsync(
            new CommentListQuery(query.TaskId, normalized.Page, normalized.PageSize),
            cancellationToken);
        var items = await MapCommentsAsync(page.Items, cancellationToken);
        return new CommentListResponse(items, normalized.Page, normalized.PageSize, page.TotalCount);
    }

    /// <summary>
    /// Adds a comment. Anyone who can see the task may comment.
    /// </summary>
    /// <param name="command"><see cref="CreateCommentCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created comment.</returns>
    public async Task<CommentResponse> CreateAsync(CreateCommentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireVisibleLiveTaskAsync(command.TaskId, cancellationToken);
        if (!TaskPermissions.CanComment(context.ToCheck()))
        {
            throw new ForbiddenAppException();
        }

        var now = _clock.UtcNow;
        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            TaskId = context.Task.Id,
            AuthorId = context.Actor.Id,
            Body = TaskInputValidator.RequireCommentBody(command.Body.Body),
            CreatedAt = now,
            UpdatedAt = now,
        };
        await _comments.AddAsync(comment, cancellationToken);
        context.Task.UpdatedAt = now;
        await RecordAsync(
            new CommentEventNotice(
                context,
                "CommentAdded",
                new { commentId = comment.Id, authorId = comment.AuthorId, body = comment.Body }),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return TaskMappings.ToComment(new CommentMap(comment, context.Actor, _avatarUrls));
    }

    /// <summary>
    /// Updates a comment. Only the author may edit.
    /// </summary>
    /// <param name="command"><see cref="UpdateCommentCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated comment.</returns>
    public async Task<CommentResponse> UpdateAsync(UpdateCommentCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Route);
        ArgumentNullException.ThrowIfNull(command.Body);
        var loaded = await RequireLiveCommentAsync(command.Route, cancellationToken);
        if (!TaskPermissions.CanEditComment(new CommentAccessCheck(loaded.Context.ToCheck(), loaded.Comment)))
        {
            throw new ForbiddenAppException();
        }

        loaded.Comment.Body = TaskInputValidator.RequireCommentBody(command.Body.Body);
        loaded.Comment.UpdatedAt = _clock.UtcNow;
        loaded.Context.Task.UpdatedAt = loaded.Comment.UpdatedAt;
        await RecordAsync(
            new CommentEventNotice(
                loaded.Context,
                "CommentUpdated",
                new { commentId = loaded.Comment.Id, body = loaded.Comment.Body }),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        var author = await _users.GetByIdAsync(loaded.Comment.AuthorId, cancellationToken)
            ?? throw new NotFoundAppException("User was not found.");
        return TaskMappings.ToComment(new CommentMap(loaded.Comment, author, _avatarUrls));
    }

    /// <summary>
    /// Soft-deletes a comment.
    /// </summary>
    /// <param name="route"><see cref="CommentRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the comment is hidden.</returns>
    public async Task DeleteAsync(CommentRoute route, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(route);
        var loaded = await RequireLiveCommentAsync(route, cancellationToken);
        if (!TaskPermissions.CanDeleteComment(new CommentAccessCheck(loaded.Context.ToCheck(), loaded.Comment)))
        {
            throw new ForbiddenAppException();
        }

        var now = _clock.UtcNow;
        loaded.Comment.DeletedAt = now;
        loaded.Comment.UpdatedAt = now;
        loaded.Context.Task.UpdatedAt = now;
        await RecordAsync(
            new CommentEventNotice(
                loaded.Context,
                "CommentDeleted",
                new { commentId = loaded.Comment.Id, deletedAt = now }),
            cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<LoadedComment> RequireLiveCommentAsync(CommentRoute route, CancellationToken cancellationToken)
    {
        var context = await _access.RequireVisibleLiveTaskAsync(route.TaskId, cancellationToken);
        var comment = await _comments.GetByIdAsync(route.CommentId, cancellationToken);
        if (comment is null || comment.IsDeleted || comment.TaskId != route.TaskId)
        {
            throw new NotFoundAppException("Comment was not found.");
        }

        return new LoadedComment(context, comment);
    }

    private async Task<IEnumerable<CommentResponse>> MapCommentsAsync(
        IEnumerable<Comment> comments,
        CancellationToken cancellationToken)
    {
        var commentList = comments as ICollection<Comment> ?? comments.ToList();
        var authors = await _users.ListByIdsAsync(commentList.Select(item => item.AuthorId).Distinct(), cancellationToken);
        var authorsById = authors.ToDictionary(user => user.Id);
        return commentList
            .Where(item => authorsById.ContainsKey(item.AuthorId))
            .Select(item => TaskMappings.ToComment(new CommentMap(item, authorsById[item.AuthorId], _avatarUrls)));
    }

    private Task RecordAsync(CommentEventNotice notice, CancellationToken cancellationToken)
    {
        return _events.RecordAsync(
            new TaskDomainEvent(
                Guid.NewGuid(),
                _clock.UtcNow,
                notice.Context.Actor.Id,
                notice.Context.Project.Id,
                notice.Context.Task.Id,
                notice.EventType,
                notice.Payload),
            cancellationToken);
    }
}

/// <summary>
/// Comment list command combining the task id and query.
/// </summary>
/// <param name="TaskId">Task identifier.</param>
/// <param name="Request"><see cref="CommentListRequest"/>.</param>
public sealed record CommentListQueryCommand(Guid TaskId, CommentListRequest Request);

internal sealed record LoadedComment(TaskAccessContext Context, Comment Comment);

internal sealed record CommentEventNotice(TaskAccessContext Context, string EventType, object Payload);

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Request to create a task.
/// </summary>
/// <param name="ProjectId">Owning project identifier.</param>
/// <param name="TypeId">Task type identifier.</param>
/// <param name="Title">Title, 1..200 characters.</param>
/// <param name="Description">Optional description, at most 4000 characters.</param>
/// <param name="AssigneeId">Optional assignee. Must be a project member.</param>
/// <param name="CoAuthorIds">Optional coauthors. Must be project members.</param>
/// <param name="WatcherIds">Optional watchers. Must be project members.</param>
public sealed record CreateTaskRequest(
    Guid? ProjectId,
    Guid? TypeId,
    string? Title,
    string? Description,
    Guid? AssigneeId,
    IEnumerable<Guid>? CoAuthorIds,
    IEnumerable<Guid>? WatcherIds);

/// <summary>
/// Create command combining the body and idempotency key.
/// </summary>
/// <param name="Body"><see cref="CreateTaskRequest"/>.</param>
/// <param name="IdempotencyKey">Required Idempotency-Key header.</param>
public sealed record CreateTaskCommand(CreateTaskRequest Body, string? IdempotencyKey);

/// <summary>
/// Result of an idempotent create.
/// </summary>
/// <param name="Task"><see cref="TaskDetailResponse"/>.</param>
/// <param name="Replayed">Whether the key replayed an existing task.</param>
public sealed record CreateTaskResult(TaskDetailResponse Task, bool Replayed);

/// <summary>
/// Request to update task fields and people. Status is not changed here.
/// </summary>
/// <param name="Title">Replacement title.</param>
/// <param name="Description">Replacement description. Empty clears the description.</param>
/// <param name="TypeId">Replacement type identifier.</param>
/// <param name="AssigneeId">Replacement assignee.</param>
/// <param name="ClearAssignee">When true, removes the assignee.</param>
/// <param name="CoAuthorIds">Replacement coauthors.</param>
/// <param name="WatcherIds">Replacement watchers.</param>
public sealed record UpdateTaskRequest(
    string? Title,
    string? Description,
    Guid? TypeId,
    Guid? AssigneeId,
    bool? ClearAssignee,
    IEnumerable<Guid>? CoAuthorIds,
    IEnumerable<Guid>? WatcherIds);

/// <summary>
/// Update command combining the route id and body.
/// </summary>
/// <param name="TaskId">Task identifier.</param>
/// <param name="Body"><see cref="UpdateTaskRequest"/>.</param>
public sealed record UpdateTaskCommand(Guid TaskId, UpdateTaskRequest Body);

/// <summary>
/// Request to change task status.
/// </summary>
/// <param name="StatusId">Target status identifier.</param>
public sealed record ChangeTaskStatusRequest(Guid? StatusId);

/// <summary>
/// Status-change command combining the route id and body.
/// </summary>
/// <param name="TaskId">Task identifier.</param>
/// <param name="Body"><see cref="ChangeTaskStatusRequest"/>.</param>
public sealed record ChangeTaskStatusCommand(Guid TaskId, ChangeTaskStatusRequest Body);

/// <summary>
/// Query-string parameters for the task list.
/// </summary>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size, default 20, max 100.</param>
/// <param name="ProjectId">Optional project filter.</param>
/// <param name="Status">Optional status identifier or name.</param>
/// <param name="TypeId">Optional type filter.</param>
/// <param name="AssigneeId">Optional assignee filter.</param>
/// <param name="ReporterId">Optional reporter filter.</param>
/// <param name="Search">Optional title or description search.</param>
/// <param name="Sort">Sort field: createdAt, updatedAt, title, status, or assignee.</param>
/// <param name="SortDir">Optional sort direction: asc or desc.</param>
/// <param name="GroupBy">Optional grouping: status, assignee, type, or project.</param>
public sealed record TaskListRequest(
    int? Page,
    int? PageSize,
    Guid? ProjectId,
    string? Status,
    Guid? TypeId,
    Guid? AssigneeId,
    Guid? ReporterId,
    string? Search,
    string? Sort,
    string? SortDir,
    string? GroupBy);

/// <summary>
/// Compact person shown on list items and the task card.
/// </summary>
/// <param name="Id">User identifier.</param>
/// <param name="Email">Email address.</param>
/// <param name="DisplayName">Formatted display name.</param>
/// <param name="AvatarUrl">Avatar URL.</param>
public sealed record TaskPersonResponse(Guid Id, string Email, string DisplayName, string AvatarUrl);

/// <summary>
/// Status summary.
/// </summary>
/// <param name="Id">Status identifier.</param>
/// <param name="Name">Status name.</param>
/// <param name="IsFinal">Whether the status is final.</param>
public sealed record TaskStatusResponse(Guid Id, string Name, bool IsFinal);

/// <summary>
/// Compact task list item.
/// </summary>
/// <param name="Id">Task identifier.</param>
/// <param name="Title">Title.</param>
/// <param name="Status"><see cref="TaskStatusResponse"/>.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="UpdatedAt">UTC last-update timestamp.</param>
/// <param name="DisplayUser"><see cref="TaskPersonResponse"/>.</param>
public sealed record TaskListItemResponse(
    Guid Id,
    string Title,
    TaskStatusResponse Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    TaskPersonResponse DisplayUser);

/// <summary>
/// Group of compact task list items.
/// </summary>
/// <param name="Key">Group key.</param>
/// <param name="TotalCount">Total tasks in the group.</param>
/// <param name="Items"><see cref="TaskListItemResponse"/>.</param>
public sealed record TaskGroupResponse(
    string Key,
    int TotalCount,
    IEnumerable<TaskListItemResponse> Items);

/// <summary>
/// Task list payload. Without groupBy, items/page/pageSize/totalCount are set.
/// With groupBy, groups is set.
/// </summary>
/// <param name="Items"><see cref="TaskListItemResponse"/>.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
/// <param name="TotalCount">Total matching tasks when not grouped.</param>
/// <param name="Groups"><see cref="TaskGroupResponse"/>.</param>
public sealed record TaskListResponse(
    IEnumerable<TaskListItemResponse>? Items,
    int Page,
    int PageSize,
    int? TotalCount,
    IEnumerable<TaskGroupResponse>? Groups);

/// <summary>
/// Project summary on the task card.
/// </summary>
/// <param name="Id">Project identifier.</param>
/// <param name="Name">Project name.</param>
public sealed record TaskProjectResponse(Guid Id, string Name);

/// <summary>
/// Type summary on the task card.
/// </summary>
/// <param name="Id">Type identifier.</param>
/// <param name="Name">Type name.</param>
public sealed record TaskTypeSummaryResponse(Guid Id, string Name);

/// <summary>
/// Actions the caller may perform on the task.
/// </summary>
/// <param name="CanEdit">Whether fields and people other than assignment may be edited.</param>
/// <param name="CanAssign">Whether the assignee may be changed.</param>
/// <param name="CanChangeStatus">Whether status may be changed.</param>
/// <param name="CanDelete">Whether the task may be soft-deleted.</param>
/// <param name="CanRestore">Whether the task may be restored.</param>
/// <param name="CanComment">Whether the caller may comment.</param>
/// <param name="CanTake">Whether the caller may take the unassigned task.</param>
public sealed record TaskAllowedActionsResponse(
    bool CanEdit,
    bool CanAssign,
    bool CanChangeStatus,
    bool CanDelete,
    bool CanRestore,
    bool CanComment,
    bool CanTake);

/// <summary>
/// Full task card.
/// </summary>
/// <param name="Id">Task identifier.</param>
/// <param name="Title">Title.</param>
/// <param name="Description">Optional description.</param>
/// <param name="Project"><see cref="TaskProjectResponse"/>.</param>
/// <param name="Type"><see cref="TaskTypeSummaryResponse"/>.</param>
/// <param name="Status"><see cref="TaskStatusResponse"/>.</param>
/// <param name="Reporter"><see cref="TaskPersonResponse"/>.</param>
/// <param name="Assignee"><see cref="TaskPersonResponse"/>.</param>
/// <param name="CoAuthors"><see cref="TaskPersonResponse"/>.</param>
/// <param name="Watchers"><see cref="TaskPersonResponse"/>.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="UpdatedAt">UTC last-update timestamp.</param>
/// <param name="AllowedActions"><see cref="TaskAllowedActionsResponse"/>.</param>
/// <param name="AllowedNextStatuses"><see cref="TaskStatusResponse"/>.</param>
/// <param name="Comments"><see cref="CommentListResponse"/>.</param>
public sealed record TaskDetailResponse(
    Guid Id,
    string Title,
    string? Description,
    TaskProjectResponse Project,
    TaskTypeSummaryResponse Type,
    TaskStatusResponse Status,
    TaskPersonResponse Reporter,
    TaskPersonResponse? Assignee,
    IEnumerable<TaskPersonResponse> CoAuthors,
    IEnumerable<TaskPersonResponse> Watchers,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    TaskAllowedActionsResponse AllowedActions,
    IEnumerable<TaskStatusResponse> AllowedNextStatuses,
    CommentListResponse Comments);

/// <summary>
/// Request to create a comment.
/// </summary>
/// <param name="Body">Comment body, 1..4000 characters.</param>
public sealed record CreateCommentRequest(string? Body);

/// <summary>
/// Request to update a comment.
/// </summary>
/// <param name="Body">Replacement body, 1..4000 characters.</param>
public sealed record UpdateCommentRequest(string? Body);

/// <summary>
/// Create-comment command.
/// </summary>
/// <param name="TaskId">Task identifier.</param>
/// <param name="Body"><see cref="CreateCommentRequest"/>.</param>
public sealed record CreateCommentCommand(Guid TaskId, CreateCommentRequest Body);

/// <summary>
/// Update-comment command.
/// </summary>
/// <param name="Route"><see cref="CommentRoute"/>.</param>
/// <param name="Body"><see cref="UpdateCommentRequest"/>.</param>
public sealed record UpdateCommentCommand(CommentRoute Route, UpdateCommentRequest Body);

/// <summary>
/// Task and comment identifiers from the route.
/// </summary>
/// <param name="TaskId">Task identifier.</param>
/// <param name="CommentId">Comment identifier.</param>
public sealed record CommentRoute(Guid TaskId, Guid CommentId);

/// <summary>
/// Query-string parameters for the comment list.
/// </summary>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size, default 20, max 100.</param>
public sealed record CommentListRequest(int? Page, int? PageSize);

/// <summary>
/// Comment payload.
/// </summary>
/// <param name="Id">Comment identifier.</param>
/// <param name="TaskId">Task identifier.</param>
/// <param name="Author"><see cref="TaskPersonResponse"/>.</param>
/// <param name="Body">Comment body.</param>
/// <param name="CreatedAt">UTC creation timestamp.</param>
/// <param name="UpdatedAt">UTC last-update timestamp.</param>
public sealed record CommentResponse(
    Guid Id,
    Guid TaskId,
    TaskPersonResponse Author,
    string Body,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Paginated comment list.
/// </summary>
/// <param name="Items"><see cref="CommentResponse"/>.</param>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
/// <param name="TotalCount">Total live comments.</param>
public sealed record CommentListResponse(
    IEnumerable<CommentResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Tasks;

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Maps task and comment input to application validation errors.
/// </summary>
public static class TaskInputValidator
{
    private static readonly JsonSerializerOptions HashJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>
    /// Validates a task title.
    /// </summary>
    /// <param name="title">Raw title.</param>
    /// <returns>Trimmed title.</returns>
    public static string RequireTitle(string? title)
    {
        try
        {
            return TaskFieldRules.RequireTitle(title);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("title", exception.Message);
        }
    }

    /// <summary>
    /// Validates an optional description.
    /// </summary>
    /// <param name="description">Raw description.</param>
    /// <returns>Trimmed description, or <see langword="null"/>.</returns>
    public static string? OptionalDescription(string? description)
    {
        try
        {
            return TaskFieldRules.OptionalDescription(description);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("description", exception.Message);
        }
    }

    /// <summary>
    /// Validates a comment body.
    /// </summary>
    /// <param name="body">Raw body.</param>
    /// <returns>Trimmed body.</returns>
    public static string RequireCommentBody(string? body)
    {
        try
        {
            return TaskFieldRules.RequireCommentBody(body);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("body", exception.Message);
        }
    }

    /// <summary>
    /// Validates the Idempotency-Key header.
    /// </summary>
    /// <param name="key">Raw header value.</param>
    /// <returns>Trimmed key.</returns>
    public static string RequireIdempotencyKey(string? key)
    {
        try
        {
            return IdempotencyRules.RequireKey(key);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("idempotencyKey", exception.Message);
        }
    }

    /// <summary>
    /// Validates list pagination, sort, and grouping.
    /// </summary>
    /// <param name="request"><see cref="TaskListRequest"/>.</param>
    /// <returns>Normalized list query values.</returns>
    public static NormalizedTaskListRequest NormalizeList(TaskListRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            var page = TaskListRules.RequirePage(request.Page);
            var pageSize = TaskListRules.RequirePageSize(request.PageSize);
            var sort = TaskListRules.RequireSort(request.Sort);
            var descending = TaskListRules.RequireSortDescending(new TaskSortDirectionRequest(sort, request.SortDir));
            var groupBy = TaskListRules.OptionalGroupBy(request.GroupBy);
            var search = RequireSearch(request.Search);
            var status = string.IsNullOrWhiteSpace(request.Status) ? null : request.Status.Trim();
            return new NormalizedTaskListRequest(
                page,
                pageSize,
                request.ProjectId,
                status,
                request.TypeId,
                request.AssigneeId,
                request.ReporterId,
                search,
                sort,
                descending,
                groupBy);
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("query", exception.Message);
        }
    }

    /// <summary>
    /// Validates comment list pagination.
    /// </summary>
    /// <param name="request"><see cref="CommentListRequest"/>.</param>
    /// <returns>Normalized page and page size.</returns>
    public static NormalizedCommentListRequest NormalizeCommentList(CommentListRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        try
        {
            return new NormalizedCommentListRequest(
                TaskListRules.RequirePage(request.Page),
                TaskListRules.RequirePageSize(request.PageSize));
        }
        catch (ArgumentException exception)
        {
            throw new ValidationAppException("query", exception.Message);
        }
    }

    /// <summary>
    /// Builds a canonical create fingerprint without membership or project-state checks.
    /// </summary>
    /// <param name="request"><see cref="CreateTaskRequest"/>.</param>
    /// <returns>Fingerprint used for idempotency hashing.</returns>
    public static CreateTaskFingerprint CanonicalCreateFingerprint(CreateTaskRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var title = request.Title?.Trim() ?? string.Empty;
        var description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        return new CreateTaskFingerprint(
            request.ProjectId ?? Guid.Empty,
            request.TypeId ?? Guid.Empty,
            title,
            description,
            request.AssigneeId,
            CanonicalIds(request.CoAuthorIds),
            CanonicalIds(request.WatcherIds));
    }

    /// <summary>
    /// Builds a stable hash of a create body for idempotency comparison.
    /// </summary>
    /// <param name="request"><see cref="CreateTaskFingerprint"/>.</param>
    /// <returns>SHA-256 hex hash.</returns>
    public static string HashCreateBody(CreateTaskFingerprint request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var json = JsonSerializer.Serialize(request, HashJsonOptions);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes);
    }

    /// <summary>
    /// Deduplicates identifiers while preserving order.
    /// </summary>
    /// <param name="ids">Raw identifiers.</param>
    /// <returns>Distinct identifiers.</returns>
    public static IReadOnlyList<Guid> DistinctIds(IEnumerable<Guid>? ids)
    {
        if (ids is null)
        {
            return [];
        }

        var materialized = ids as IReadOnlyList<Guid> ?? ids.ToList();
        if (materialized.Count == 0)
        {
            return [];
        }

        var seen = new HashSet<Guid>();
        var result = new List<Guid>();
        foreach (var id in materialized)
        {
            if (id == Guid.Empty)
            {
                throw new ValidationAppException("people", "User identifiers must be non-empty.");
            }

            if (seen.Add(id))
            {
                result.Add(id);
            }
        }

        return result;
    }

    private static string? RequireSearch(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return null;
        }

        var trimmed = search.Trim();
        if (trimmed.Length > TaskListRules.MaxSearchLength)
        {
            throw new ArgumentException(
                $"Search must be at most {TaskListRules.MaxSearchLength} characters.",
                nameof(search));
        }

        return trimmed;
    }

    private static IReadOnlyList<Guid> CanonicalIds(IEnumerable<Guid>? ids)
    {
        if (ids is null)
        {
            return [];
        }

        var materialized = ids as IReadOnlyList<Guid> ?? ids.ToList();
        if (materialized.Count == 0)
        {
            return [];
        }

        return materialized.Where(id => id != Guid.Empty).Distinct().OrderBy(id => id).ToList();
    }
}

/// <summary>
/// Normalized task list query.
/// </summary>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
/// <param name="ProjectId">Optional project filter.</param>
/// <param name="Status">Optional status identifier or name.</param>
/// <param name="TypeId">Optional type filter.</param>
/// <param name="AssigneeId">Optional assignee filter.</param>
/// <param name="ReporterId">Optional reporter filter.</param>
/// <param name="Search">Optional search.</param>
/// <param name="Sort">Sort field.</param>
/// <param name="SortDescending">Whether sort is descending.</param>
/// <param name="GroupBy">Optional group-by field.</param>
public sealed record NormalizedTaskListRequest(
    int Page,
    int PageSize,
    Guid? ProjectId,
    string? Status,
    Guid? TypeId,
    Guid? AssigneeId,
    Guid? ReporterId,
    string? Search,
    string Sort,
    bool SortDescending,
    string? GroupBy);

/// <summary>
/// Normalized comment list pagination.
/// </summary>
/// <param name="Page">1-based page.</param>
/// <param name="PageSize">Page size.</param>
public sealed record NormalizedCommentListRequest(int Page, int PageSize);

/// <summary>
/// Canonical create body used for idempotency hashing.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="TypeId">Type identifier.</param>
/// <param name="Title">Title.</param>
/// <param name="Description">Optional description.</param>
/// <param name="AssigneeId">Optional assignee.</param>
/// <param name="CoAuthorIds">Sorted coauthor identifiers.</param>
/// <param name="WatcherIds">Sorted watcher identifiers.</param>
public sealed record CreateTaskFingerprint(
    Guid ProjectId,
    Guid TypeId,
    string Title,
    string? Description,
    Guid? AssigneeId,
    IReadOnlyList<Guid> CoAuthorIds,
    IReadOnlyList<Guid> WatcherIds);

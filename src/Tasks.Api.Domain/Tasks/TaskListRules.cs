namespace Tasks.Api.Domain.Tasks;

/// <summary>
/// Pagination, sort, and grouping rules for the task list.
/// </summary>
public static class TaskListRules
{
    /// <summary>
    /// Default page size.
    /// </summary>
    public const int DefaultPageSize = 20;

    /// <summary>
    /// Maximum page size.
    /// </summary>
    public const int MaxPageSize = 100;

    /// <summary>
    /// Default comment page size on the task card.
    /// </summary>
    public const int DefaultCommentPageSize = 20;

    /// <summary>
    /// Maximum search string length.
    /// </summary>
    public const int MaxSearchLength = 200;

    /// <summary>
    /// Allowed sort fields.
    /// </summary>
    public static readonly IReadOnlySet<string> SortFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "createdAt",
        "updatedAt",
        "title",
        "status",
        "assignee",
    };

    /// <summary>
    /// Allowed group-by fields.
    /// </summary>
    public static readonly IReadOnlySet<string> GroupByFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "status",
        "assignee",
        "type",
        "project",
    };

    /// <summary>
    /// Normalizes a 1-based page number.
    /// </summary>
    /// <param name="page">Requested page.</param>
    /// <returns>Page number.</returns>
    public static int RequirePage(int? page)
    {
        var value = page ?? 1;
        if (value < 1)
        {
            throw new ArgumentException("Page must be 1 or greater.", nameof(page));
        }

        return value;
    }

    /// <summary>
    /// Normalizes page size.
    /// </summary>
    /// <param name="pageSize">Requested page size.</param>
    /// <returns>Page size.</returns>
    public static int RequirePageSize(int? pageSize)
    {
        var value = pageSize ?? DefaultPageSize;
        if (value < 1 || value > MaxPageSize)
        {
            throw new ArgumentException($"Page size must be 1..{MaxPageSize}.", nameof(pageSize));
        }

        return value;
    }

    /// <summary>
    /// Normalizes the sort field. Defaults to createdAt.
    /// </summary>
    /// <param name="sort">Requested sort field.</param>
    /// <returns>Canonical sort field.</returns>
    public static string RequireSort(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return "createdAt";
        }

        var trimmed = sort.Trim();
        if (!SortFields.Contains(trimmed))
        {
            throw new ArgumentException("Sort must be createdAt, updatedAt, title, status, or assignee.", nameof(sort));
        }

        return SortFields.First(field => string.Equals(field, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Normalizes sort direction. Defaults to descending for dates and ascending otherwise.
    /// </summary>
    /// <param name="request"><see cref="TaskSortDirectionRequest"/>.</param>
    /// <returns><see langword="true"/> for descending order.</returns>
    public static bool RequireSortDescending(TaskSortDirectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.SortDir))
        {
            return request.Sort is "createdAt" or "updatedAt";
        }

        if (string.Equals(request.SortDir.Trim(), "desc", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(request.SortDir.Trim(), "asc", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        throw new ArgumentException("Sort direction must be asc or desc.", nameof(request));
    }

    /// <summary>
    /// Normalizes an optional group-by field.
    /// </summary>
    /// <param name="groupBy">Requested group-by field.</param>
    /// <returns>Canonical group-by field, or <see langword="null"/>.</returns>
    public static string? OptionalGroupBy(string? groupBy)
    {
        if (string.IsNullOrWhiteSpace(groupBy))
        {
            return null;
        }

        var trimmed = groupBy.Trim();
        if (!GroupByFields.Contains(trimmed))
        {
            throw new ArgumentException("GroupBy must be status, assignee, type, or project.", nameof(groupBy));
        }

        return GroupByFields.First(field => string.Equals(field, trimmed, StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Sort field and optional direction.
/// </summary>
/// <param name="Sort">Canonical sort field.</param>
/// <param name="SortDir">Optional direction.</param>
public sealed record TaskSortDirectionRequest(string Sort, string? SortDir);

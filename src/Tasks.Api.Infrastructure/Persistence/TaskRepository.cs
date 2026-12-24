using Microsoft.EntityFrameworkCore;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="ITaskRepository"/>.
/// </summary>
public sealed class TaskRepository : ITaskRepository
{
    private const string UnassignedGroupKey = "unassigned";

    private readonly TasksDbContext _dbContext;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskRepository"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    public TaskRepository(TasksDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return QueryWithPeople()
            .FirstOrDefaultAsync(task => task.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskItem>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return [];
        }

        return await QueryForList()
            .Where(task => ids.Contains(task.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(task);
        await _dbContext.Tasks.AddAsync(task, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void ReplaceCoAuthors(TaskPeopleReplace change)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(change.Task);
        _dbContext.TaskCoAuthors.RemoveRange(change.Task.CoAuthors);
        change.Task.CoAuthors.Clear();
        foreach (var userId in change.UserIds)
        {
            change.Task.CoAuthors.Add(new TaskCoAuthor
            {
                TaskId = change.Task.Id,
                UserId = userId,
                CreatedAt = change.Now,
            });
        }
    }

    /// <inheritdoc />
    public void ReplaceWatchers(TaskPeopleReplace change)
    {
        ArgumentNullException.ThrowIfNull(change);
        ArgumentNullException.ThrowIfNull(change.Task);
        _dbContext.TaskWatchers.RemoveRange(change.Task.Watchers);
        change.Task.Watchers.Clear();
        foreach (var userId in change.UserIds)
        {
            change.Task.Watchers.Add(new TaskWatcher
            {
                TaskId = change.Task.Id,
                UserId = userId,
                CreatedAt = change.Now,
            });
        }
    }

    /// <inheritdoc />
    public async Task<TaskListPage> ListAsync(TaskListQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var filtered = ApplyFilters(VisibleLiveTasks(query), query);
        var total = await filtered.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = await ApplySort(filtered, query)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return new TaskListPage(items, total);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ClearedMemberTask>> ClearMemberAssignmentsAsync(
        ProjectMemberKey key,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var tasks = await QueryWithPeople()
            .Where(task => task.ProjectId == key.ProjectId
                && (task.AssigneeId == key.UserId
                    || task.CoAuthors.Any(item => item.UserId == key.UserId)
                    || task.Watchers.Any(item => item.UserId == key.UserId)))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var cleared = new List<ClearedMemberTask>(tasks.Count);
        foreach (var task in tasks)
        {
            var previousAssignee = task.AssigneeId;
            if (task.AssigneeId == key.UserId)
            {
                task.AssigneeId = null;
            }

            var coauthors = task.CoAuthors.Where(item => item.UserId == key.UserId).ToList();
            _dbContext.TaskCoAuthors.RemoveRange(coauthors);
            foreach (var coauthor in coauthors)
            {
                task.CoAuthors.Remove(coauthor);
            }

            var watchers = task.Watchers.Where(item => item.UserId == key.UserId).ToList();
            _dbContext.TaskWatchers.RemoveRange(watchers);
            foreach (var watcher in watchers)
            {
                task.Watchers.Remove(watcher);
            }

            cleared.Add(new ClearedMemberTask(task, previousAssignee));
        }

        return cleared;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<TaskListGroup>> ListGroupedAsync(
        TaskListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (string.IsNullOrWhiteSpace(query.GroupBy))
        {
            throw new InvalidOperationException("GroupBy is required for a grouped list.");
        }

        var filtered = ApplyFilters(VisibleLiveTasks(query), query);
        var counts = await GroupCountsAsync(new TaskGroupKeyQuery(filtered, query.GroupBy), cancellationToken)
            .ConfigureAwait(false);
        var groups = new List<TaskListGroup>();
        foreach (var group in counts)
        {
            var groupQuery = ApplyGroupKey(new TaskGroupFilter(filtered, query.GroupBy, group.Key));
            var items = await ApplySort(groupQuery, query)
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            groups.Add(new TaskListGroup(group.Key, group.TotalCount, items));
        }

        return groups;
    }

    private IQueryable<TaskItem> QueryWithPeople()
    {
        return _dbContext.Tasks
            .Include(task => task.CoAuthors)
            .Include(task => task.Watchers);
    }

    private IQueryable<TaskItem> QueryForList()
    {
        return _dbContext.Tasks.AsNoTracking();
    }

    private IQueryable<TaskItem> VisibleLiveTasks(TaskListQuery query)
    {
        var tasks = QueryForList()
            .Where(task => task.DeletedAt == null && task.Project.DeletedAt == null);
        if (query.IsSystemAdmin)
        {
            return tasks;
        }

        return tasks.Where(task =>
            task.Project.Members.Any(member =>
                member.UserId == query.ActorId && member.Role != ProjectRole.Viewer)
            || task.ReporterId == query.ActorId
            || task.AssigneeId == query.ActorId
            || task.CoAuthors.Any(item => item.UserId == query.ActorId)
            || task.Watchers.Any(item => item.UserId == query.ActorId));
    }

    private IQueryable<TaskItem> ApplyFilters(IQueryable<TaskItem> source, TaskListQuery query)
    {
        var filtered = source;
        if (query.ProjectId is not null)
        {
            filtered = filtered.Where(task => task.ProjectId == query.ProjectId.Value);
        }

        if (query.TypeId is not null)
        {
            filtered = filtered.Where(task => task.TypeId == query.TypeId.Value);
        }

        if (query.AssigneeId is not null)
        {
            filtered = filtered.Where(task => task.AssigneeId == query.AssigneeId.Value);
        }

        if (query.ReporterId is not null)
        {
            filtered = filtered.Where(task => task.ReporterId == query.ReporterId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.ToLowerInvariant();
            filtered = filtered.Where(task =>
                task.Title.ToLower().Contains(term)
                || (task.Description != null && task.Description.ToLower().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            filtered = ApplyStatusFilter(filtered, query.Status);
        }

        return filtered;
    }

    private IQueryable<TaskItem> ApplyStatusFilter(IQueryable<TaskItem> source, string status)
    {
        if (Guid.TryParse(status, out var statusId))
        {
            return source.Where(task => task.StatusId == statusId);
        }

        var normalized = status.ToLowerInvariant();
        return source.Where(task => _dbContext.TaskTypeStatuses.Any(item =>
            item.TaskTypeId == task.TypeId
            && item.StatusId == task.StatusId
            && item.NameNormalized == normalized));
    }

    private IQueryable<TaskItem> ApplySort(IQueryable<TaskItem> source, TaskListQuery query)
    {
        return query.Sort switch
        {
            "updatedAt" => query.SortDescending
                ? source.OrderByDescending(task => task.UpdatedAt).ThenBy(task => task.Id)
                : source.OrderBy(task => task.UpdatedAt).ThenBy(task => task.Id),
            "title" => query.SortDescending
                ? source.OrderByDescending(task => task.Title).ThenBy(task => task.Id)
                : source.OrderBy(task => task.Title).ThenBy(task => task.Id),
            "status" => ApplyStatusSort(source, query.SortDescending),
            "assignee" => ApplyAssigneeSort(source, query.SortDescending),
            _ => query.SortDescending
                ? source.OrderByDescending(task => task.CreatedAt).ThenBy(task => task.Id)
                : source.OrderBy(task => task.CreatedAt).ThenBy(task => task.Id),
        };
    }

    private IQueryable<TaskItem> ApplyStatusSort(IQueryable<TaskItem> source, bool descending)
    {
        var joined = source.Join(
            _dbContext.TaskTypeStatuses,
            task => new { task.TypeId, task.StatusId },
            status => new { TypeId = status.TaskTypeId, status.StatusId },
            (task, status) => new { task, status.Name });
        var ordered = descending
            ? joined.OrderByDescending(item => item.Name).ThenBy(item => item.task.Id)
            : joined.OrderBy(item => item.Name).ThenBy(item => item.task.Id);
        return ordered.Select(item => item.task);
    }

    private IQueryable<TaskItem> ApplyAssigneeSort(IQueryable<TaskItem> source, bool descending)
    {
        var joined = source.GroupJoin(
            _dbContext.Users,
            task => task.AssigneeId,
            user => user.Id,
            (task, users) => new { task, name = users.Select(user => user.LastName).FirstOrDefault() });
        var ordered = descending
            ? joined.OrderByDescending(item => item.name).ThenBy(item => item.task.Id)
            : joined.OrderBy(item => item.name).ThenBy(item => item.task.Id);
        return ordered.Select(item => item.task);
    }

    private static async Task<IReadOnlyList<TaskGroupCount>> GroupCountsAsync(
        TaskGroupKeyQuery query,
        CancellationToken cancellationToken)
    {
        if (query.GroupBy == "assignee")
        {
            var rows = await query.Source
                .GroupBy(task => task.AssigneeId)
                .Select(group => new { group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            return rows
                .Select(row => new TaskGroupCount(row.Key is null ? UnassignedGroupKey : row.Key.Value.ToString(), row.Count))
                .OrderBy(row => row.Key, StringComparer.Ordinal)
                .ToList();
        }

        if (query.GroupBy == "status")
        {
            var rows = await query.Source
                .GroupBy(task => task.StatusId)
                .Select(group => new { group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            return rows
                .Select(row => new TaskGroupCount(row.Key.ToString(), row.Count))
                .OrderBy(row => row.Key, StringComparer.Ordinal)
                .ToList();
        }

        if (query.GroupBy == "type")
        {
            var rows = await query.Source
                .GroupBy(task => task.TypeId)
                .Select(group => new { group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);
            return rows
                .Select(row => new TaskGroupCount(row.Key.ToString(), row.Count))
                .OrderBy(row => row.Key, StringComparer.Ordinal)
                .ToList();
        }

        var projects = await query.Source
            .GroupBy(task => task.ProjectId)
            .Select(group => new { group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return projects
            .Select(row => new TaskGroupCount(row.Key.ToString(), row.Count))
            .OrderBy(row => row.Key, StringComparer.Ordinal)
            .ToList();
    }

    private static IQueryable<TaskItem> ApplyGroupKey(TaskGroupFilter filter)
    {
        if (filter.GroupBy == "assignee")
        {
            if (filter.Key == UnassignedGroupKey)
            {
                return filter.Source.Where(task => task.AssigneeId == null);
            }

            var assigneeId = Guid.Parse(filter.Key);
            return filter.Source.Where(task => task.AssigneeId == assigneeId);
        }

        var id = Guid.Parse(filter.Key);
        return filter.GroupBy switch
        {
            "status" => filter.Source.Where(task => task.StatusId == id),
            "type" => filter.Source.Where(task => task.TypeId == id),
            _ => filter.Source.Where(task => task.ProjectId == id),
        };
    }
}

internal sealed record TaskGroupKeyQuery(IQueryable<TaskItem> Source, string GroupBy);

internal sealed record TaskGroupFilter(IQueryable<TaskItem> Source, string GroupBy, string Key);

internal sealed record TaskGroupCount(string Key, int TotalCount);

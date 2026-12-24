using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Projects;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Tasks;

namespace Tasks.Api.Application.Tasks;

/// <summary>
/// Creates, lists, updates, assigns, soft-deletes, and restores tasks.
/// Domain events are handed to <see cref="ITaskDomainEventSink"/> and persisted in the outbox.
/// </summary>
public sealed class TaskService
{
    private readonly ITaskRepository _tasks;
    private readonly ITaskTypeRepository _types;
    private readonly IProjectRepository _projects;
    private readonly IUserRepository _users;
    private readonly ICommentRepository _comments;
    private readonly IIdempotencyKeyRepository _idempotency;
    private readonly ITaskDomainEventSink _events;
    private readonly IAvatarUrlBuilder _avatarUrls;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly TaskAccessService _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskService"/> class.
    /// </summary>
    public TaskService(
        ITaskRepository tasks,
        ITaskTypeRepository types,
        IProjectRepository projects,
        IUserRepository users,
        ICommentRepository comments,
        IIdempotencyKeyRepository idempotency,
        ITaskDomainEventSink events,
        IAvatarUrlBuilder avatarUrls,
        IUnitOfWork unitOfWork,
        IClock clock,
        TaskAccessService access)
    {
        _tasks = tasks;
        _types = types;
        _projects = projects;
        _users = users;
        _comments = comments;
        _idempotency = idempotency;
        _events = events;
        _avatarUrls = avatarUrls;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _access = access;
    }

    /// <summary>
    /// Lists live tasks visible to the caller.
    /// </summary>
    /// <param name="request"><see cref="TaskListRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Paginated or grouped list.</returns>
    public async Task<TaskListResponse> ListAsync(TaskListRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = await _access.RequireUserAsync(cancellationToken).ConfigureAwait(false);
        var normalized = TaskInputValidator.NormalizeList(request);
        var query = new TaskListQuery(
            actor.Id,
            actor.IsSystemAdmin,
            normalized.ProjectId,
            normalized.Status,
            normalized.TypeId,
            normalized.AssigneeId,
            normalized.ReporterId,
            normalized.Search,
            normalized.Sort,
            normalized.SortDescending,
            normalized.GroupBy,
            normalized.Page,
            normalized.PageSize);

        if (normalized.GroupBy is null)
        {
            var page = await _tasks.ListAsync(query, cancellationToken).ConfigureAwait(false);
            var items = await MapListItemsAsync(page.Items, cancellationToken).ConfigureAwait(false);
            return new TaskListResponse(items, normalized.Page, normalized.PageSize, page.TotalCount, Groups: null);
        }

        var groups = await _tasks.ListGroupedAsync(query, cancellationToken).ConfigureAwait(false);
        var mappedItems = await MapListItemsAsync(
                groups.SelectMany(group => group.Items).ToList(),
                cancellationToken)
            .ConfigureAwait(false);
        var itemsById = mappedItems.ToDictionary(item => item.Id);
        var mapped = new List<TaskGroupResponse>();
        foreach (var group in groups)
        {
            var items = group.Items.Select(item => itemsById[item.Id]).ToList();
            mapped.Add(new TaskGroupResponse(group.Key, group.TotalCount, items));
        }

        return new TaskListResponse(Items: null, normalized.Page, normalized.PageSize, TotalCount: null, mapped);
    }

    /// <summary>
    /// Returns the full task card.
    /// </summary>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The task card.</returns>
    public async Task<TaskDetailResponse> GetAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var context = await _access.RequireVisibleLiveTaskAsync(taskId, cancellationToken).ConfigureAwait(false);
        return await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Creates a task in the type's initial status. Replays the same Idempotency-Key and body.
    /// </summary>
    /// <param name="command"><see cref="CreateTaskCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created or replayed task.</returns>
    public async Task<CreateTaskResult> CreateAsync(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var key = TaskInputValidator.RequireIdempotencyKey(command.IdempotencyKey);
        var actor = await _access.RequireUserAsync(cancellationToken).ConfigureAwait(false);
        await RemoveExpiredKeysAsync(cancellationToken).ConfigureAwait(false);
        var hash = TaskInputValidator.HashCreateBody(TaskInputValidator.CanonicalCreateFingerprint(command.Body));

        var existing = await _idempotency.GetAsync(new IdempotencyKeyLookup(actor.Id, key), cancellationToken)
            .ConfigureAwait(false);
        if (existing is not null)
        {
            var replay = await TryReplayAsync(new IdempotencyReplay(existing, hash), cancellationToken)
                .ConfigureAwait(false);
            if (replay is not null)
            {
                return replay;
            }
        }

        var prepared = await PrepareCreateAsync(command.Body, cancellationToken).ConfigureAwait(false);
        TaskItem? created = null;
        try
        {
            await _unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    created = await InsertCreatedTaskAsync(new TaskCreateInsert(prepared, key, hash), ct)
                        .ConfigureAwait(false);
                },
                cancellationToken).ConfigureAwait(false);
        }
        catch (ConflictAppException)
        {
            var raced = await _idempotency.GetAsync(new IdempotencyKeyLookup(actor.Id, key), cancellationToken)
                .ConfigureAwait(false);
            if (raced is null)
            {
                throw;
            }

            var replay = await TryReplayAsync(new IdempotencyReplay(raced, hash), cancellationToken)
                .ConfigureAwait(false);
            if (replay is null)
            {
                throw new ConflictAppException("The Idempotency-Key is already in use with a different body.");
            }

            return replay;
        }

        var context = await _access.RequireVisibleLiveTaskAsync(created!.Id, cancellationToken).ConfigureAwait(false);
        var detail = await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
        return new CreateTaskResult(detail, Replayed: false);
    }

    /// <summary>
    /// Updates title, description, type, and people. Status is not changed here.
    /// </summary>
    /// <param name="command"><see cref="UpdateTaskCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated task card.</returns>
    public async Task<TaskDetailResponse> UpdateAsync(UpdateTaskCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireVisibleLiveTaskAsync(command.TaskId, cancellationToken)
            .ConfigureAwait(false);
        EnsureHasUpdateFields(command.Body);

        var assigneeChanging = command.Body.AssigneeId is not null || command.Body.ClearAssignee is true;
        var fieldsChanging = command.Body.Title is not null
            || command.Body.Description is not null
            || command.Body.TypeId is not null
            || command.Body.CoAuthorIds is not null
            || command.Body.WatcherIds is not null;

        if (!fieldsChanging && !assigneeChanging)
        {
            throw new ValidationAppException("body", "At least one field is required.");
        }

        if (fieldsChanging && !TaskPermissions.CanEdit(context.ToCheck()))
        {
            throw new ForbiddenAppException();
        }

        if (assigneeChanging && !TaskPermissions.CanAssign(context.ToCheck()))
        {
            throw new ForbiddenAppException();
        }

        var previousAssignee = context.Task.AssigneeId;
        await ApplyFieldUpdatesAsync(new TaskFieldUpdate(context, command.Body), cancellationToken)
            .ConfigureAwait(false);
        context.Task.UpdatedAt = _clock.UtcNow;
        await RecordAsync(
            new TaskEventNotice(context, "TaskUpdated", BuildUpdatedPayload(context.Task, previousAssignee)),
            cancellationToken).ConfigureAwait(false);
        if (previousAssignee != context.Task.AssigneeId)
        {
            await RecordAsync(
                new TaskEventNotice(
                    context,
                    "TaskAssigned",
                    new { previousAssigneeId = previousAssignee, assigneeId = context.Task.AssigneeId }),
                cancellationToken).ConfigureAwait(false);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Changes status when the type workflow allows the transition.
    /// </summary>
    /// <param name="command"><see cref="ChangeTaskStatusCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated task card.</returns>
    public async Task<TaskDetailResponse> ChangeStatusAsync(
        ChangeTaskStatusCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireVisibleLiveTaskAsync(command.TaskId, cancellationToken)
            .ConfigureAwait(false);
        if (!TaskPermissions.CanChangeStatus(context.ToCheck()))
        {
            throw new ForbiddenAppException();
        }

        if (command.Body.StatusId is null || command.Body.StatusId == Guid.Empty)
        {
            throw new ValidationAppException("statusId", "Status is required.");
        }

        var taskType = await RequireTypeAsync(context.Task.TypeId, cancellationToken).ConfigureAwait(false);
        if (taskType.Statuses.All(status => status.StatusId != command.Body.StatusId.Value))
        {
            throw new ValidationAppException("statusId", "Status does not belong to the task type.");
        }

        if (!TaskWorkflow.IsTransitionAllowed(
                new TaskTransitionCheck(taskType.Transitions.ToList(), context.Task.StatusId, command.Body.StatusId.Value)))
        {
            throw new ConflictAppException("The status transition is not allowed.");
        }

        var fromStatusId = context.Task.StatusId;
        context.Task.StatusId = command.Body.StatusId.Value;
        context.Task.UpdatedAt = _clock.UtcNow;
        await RecordAsync(
            new TaskEventNotice(
                context,
                "TaskStatusChanged",
                new { fromStatusId, toStatusId = context.Task.StatusId }),
            cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Soft-deletes a task.
    /// </summary>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the task is hidden.</returns>
    public async Task DeleteAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var context = await _access.RequireVisibleLiveTaskAsync(taskId, cancellationToken).ConfigureAwait(false);
        if (!TaskPermissions.CanDeleteOrRestore(context.ToCheck()))
        {
            throw new ForbiddenAppException();
        }

        var now = _clock.UtcNow;
        context.Task.DeletedAt = now;
        context.Task.UpdatedAt = now;
        await RecordAsync(
            new TaskEventNotice(context, "TaskDeleted", new { deletedAt = now }),
            cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Restores a soft-deleted task whose project is live.
    /// </summary>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The restored task card.</returns>
    public async Task<TaskDetailResponse> RestoreAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var context = await _access.RequireRestorableTaskAsync(taskId, cancellationToken).ConfigureAwait(false);
        var now = _clock.UtcNow;
        context.Task.DeletedAt = null;
        context.Task.UpdatedAt = now;
        await RecordAsync(
            new TaskEventNotice(context, "TaskRestored", new { restoredAt = now }),
            cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Assigns an unassigned task to the caller without changing status.
    /// </summary>
    /// <param name="taskId">Task identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated task card.</returns>
    public async Task<TaskDetailResponse> AssignMeAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var context = await _access.RequireVisibleLiveTaskAsync(taskId, cancellationToken).ConfigureAwait(false);
        if (context.Membership is null)
        {
            throw new ForbiddenAppException();
        }

        if (context.Task.AssigneeId == context.Actor.Id)
        {
            return await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
        }

        if (!TaskPermissions.CanTake(context.ToCheck()))
        {
            if (context.Task.AssigneeId is not null)
            {
                throw new ConflictAppException("The task is already assigned.");
            }

            throw new ForbiddenAppException();
        }

        var previous = context.Task.AssigneeId;
        context.Task.AssigneeId = context.Actor.Id;
        context.Task.UpdatedAt = _clock.UtcNow;
        await RecordAsync(
            new TaskEventNotice(context, "TaskAssigned", new { previousAssigneeId = previous, assigneeId = context.Actor.Id }),
            cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
    }

    private async Task<PreparedTaskCreate> PrepareCreateAsync(
        CreateTaskRequest request,
        CancellationToken cancellationToken)
    {
        if (request.ProjectId is null || request.ProjectId == Guid.Empty)
        {
            throw new ValidationAppException("projectId", "Project is required.");
        }

        if (request.TypeId is null || request.TypeId == Guid.Empty)
        {
            throw new ValidationAppException("typeId", "Type is required.");
        }

        var projectContext = await _access.RequireCreateAsync(request.ProjectId.Value, cancellationToken)
            .ConfigureAwait(false);
        var title = TaskInputValidator.RequireTitle(request.Title);
        var description = TaskInputValidator.OptionalDescription(request.Description);
        var taskType = await _types.GetByIdAsync(
            new TaskTypeKey(projectContext.Project.Id, request.TypeId.Value),
            cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("Task type was not found.");
        if (!taskType.IsActive)
        {
            throw new ConflictAppException("Cannot create a task of an inactive type.");
        }

        var coAuthorIds = TaskInputValidator.DistinctIds(request.CoAuthorIds);
        var watcherIds = TaskInputValidator.DistinctIds(request.WatcherIds);
        await EnsureProjectMembersAsync(
            new TaskPeopleMembership(projectContext.Project.Id, request.AssigneeId, coAuthorIds, watcherIds),
            cancellationToken).ConfigureAwait(false);

        var initial = TaskWorkflow.RequireInitialStatus(taskType.Statuses);
        var fingerprint = TaskInputValidator.CanonicalCreateFingerprint(request);
        return new PreparedTaskCreate(projectContext, taskType, initial, title, description, request.AssigneeId, coAuthorIds, watcherIds, fingerprint);
    }

    private async Task<CreateTaskResult?> TryReplayAsync(IdempotencyReplay replay, CancellationToken cancellationToken)
    {
        if (!IdempotencyRules.IsActive(replay.Existing.ExpiresAt, _clock.UtcNow))
        {
            _idempotency.Remove(replay.Existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return null;
        }

        if (!IdempotencyRules.MatchesBody(replay.Existing.RequestHash, replay.RequestHash))
        {
            throw new ConflictAppException("The Idempotency-Key was already used with a different body.");
        }

        var context = await _access.RequireReplayTaskAsync(replay.Existing.TaskId, cancellationToken)
            .ConfigureAwait(false);
        var detail = await MapDetailAsync(context, cancellationToken).ConfigureAwait(false);
        return new CreateTaskResult(detail, Replayed: true);
    }

    private async Task<TaskItem> InsertCreatedTaskAsync(TaskCreateInsert insert, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var task = new TaskItem
        {
            Id = Guid.NewGuid(),
            ProjectId = insert.Prepared.Project.Project.Id,
            TypeId = insert.Prepared.TaskType.Id,
            StatusId = insert.Prepared.InitialStatus.StatusId,
            Title = insert.Prepared.Title,
            Description = insert.Prepared.Description,
            ReporterId = insert.Prepared.Project.Actor.Id,
            AssigneeId = insert.Prepared.AssigneeId,
            CreatedAt = now,
            UpdatedAt = now,
        };
        foreach (var userId in insert.Prepared.CoAuthorIds)
        {
            task.CoAuthors.Add(new TaskCoAuthor { TaskId = task.Id, UserId = userId, CreatedAt = now });
        }

        foreach (var userId in insert.Prepared.WatcherIds)
        {
            task.Watchers.Add(new TaskWatcher { TaskId = task.Id, UserId = userId, CreatedAt = now });
        }

        await _tasks.AddAsync(task, cancellationToken).ConfigureAwait(false);
        await _idempotency.AddAsync(
            new IdempotencyKey
            {
                Id = Guid.NewGuid(),
                UserId = insert.Prepared.Project.Actor.Id,
                Key = insert.Key,
                RequestHash = insert.Hash,
                TaskId = task.Id,
                CreatedAt = now,
                ExpiresAt = IdempotencyRules.ExpiresAt(now),
            },
            cancellationToken).ConfigureAwait(false);

        var access = new TaskAccessContext(
            insert.Prepared.Project.Actor,
            insert.Prepared.Project.Project,
            insert.Prepared.Project.Membership,
            task);
        await RecordAsync(
            new TaskEventNotice(
                access,
                "TaskCreated",
                new
                {
                    title = task.Title,
                    description = task.Description,
                    typeId = task.TypeId,
                    statusId = task.StatusId,
                    reporterId = task.ReporterId,
                    assigneeId = task.AssigneeId,
                    coAuthorIds = insert.Prepared.CoAuthorIds,
                    watcherIds = insert.Prepared.WatcherIds,
                }),
            cancellationToken).ConfigureAwait(false);
        if (task.AssigneeId is not null)
        {
            await RecordAsync(
                new TaskEventNotice(access, "TaskAssigned", new { previousAssigneeId = (Guid?)null, assigneeId = task.AssigneeId }),
                cancellationToken).ConfigureAwait(false);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return task;
    }

    private async Task ApplyFieldUpdatesAsync(TaskFieldUpdate update, CancellationToken cancellationToken)
    {
        var body = update.Body;
        var task = update.Context.Task;
        if (body.Title is not null)
        {
            task.Title = TaskInputValidator.RequireTitle(body.Title);
        }

        if (body.Description is not null)
        {
            task.Description = TaskInputValidator.OptionalDescription(body.Description);
        }

        if (body.TypeId is not null && body.TypeId != task.TypeId)
        {
            await ChangeTypeAsync(new TaskTypeChange(update.Context, body.TypeId.Value), cancellationToken)
                .ConfigureAwait(false);
        }

        if (body.ClearAssignee is true)
        {
            task.AssigneeId = null;
        }
        else if (body.AssigneeId is not null)
        {
            await EnsureProjectMembersAsync(
                new TaskPeopleMembership(task.ProjectId, body.AssigneeId, [], []),
                cancellationToken).ConfigureAwait(false);
            task.AssigneeId = body.AssigneeId;
        }

        if (body.CoAuthorIds is not null)
        {
            var ids = TaskInputValidator.DistinctIds(body.CoAuthorIds);
            await EnsureProjectMembersAsync(
                new TaskPeopleMembership(task.ProjectId, AssigneeId: null, ids, []),
                cancellationToken).ConfigureAwait(false);
            _tasks.ReplaceCoAuthors(new TaskPeopleReplace(task, ids, _clock.UtcNow));
        }

        if (body.WatcherIds is not null)
        {
            var ids = TaskInputValidator.DistinctIds(body.WatcherIds);
            await EnsureProjectMembersAsync(
                new TaskPeopleMembership(task.ProjectId, AssigneeId: null, [], ids),
                cancellationToken).ConfigureAwait(false);
            _tasks.ReplaceWatchers(new TaskPeopleReplace(task, ids, _clock.UtcNow));
        }
    }

    private async Task ChangeTypeAsync(TaskTypeChange change, CancellationToken cancellationToken)
    {
        var nextType = await _types.GetByIdAsync(
            new TaskTypeKey(change.Context.Task.ProjectId, change.TypeId),
            cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("Task type was not found.");
        if (!nextType.IsActive)
        {
            throw new ConflictAppException("Cannot move a task to an inactive type.");
        }

        var currentType = await RequireTypeAsync(change.Context.Task.TypeId, cancellationToken).ConfigureAwait(false);
        var currentStatus = currentType.Statuses.FirstOrDefault(status => status.StatusId == change.Context.Task.StatusId)
            ?? throw new ConflictAppException("The current status is missing from the task type.");
        var mapped = TaskWorkflow.FindStatusByName(new TaskStatusNameQuery(nextType.Statuses.ToList(), currentStatus.Name));
        if (mapped is null)
        {
            throw new ConflictAppException("The target type has no status with the current status name.");
        }

        change.Context.Task.TypeId = nextType.Id;
        change.Context.Task.StatusId = mapped.StatusId;
    }

    private async Task EnsureProjectMembersAsync(TaskPeopleMembership people, CancellationToken cancellationToken)
    {
        var ids = new HashSet<Guid>();
        if (people.AssigneeId is not null)
        {
            ids.Add(people.AssigneeId.Value);
        }

        foreach (var id in people.CoAuthorIds)
        {
            ids.Add(id);
        }

        foreach (var id in people.WatcherIds)
        {
            ids.Add(id);
        }

        if (ids.Count == 0)
        {
            return;
        }

        var members = await _projects.ListMembersAsync(people.ProjectId, cancellationToken).ConfigureAwait(false);
        var memberIds = members.Select(member => member.UserId).ToHashSet();
        if (ids.Any(userId => !memberIds.Contains(userId)))
        {
            throw new ValidationAppException("people", "Assignee, coauthors, and watchers must be project members.");
        }
    }

    private async Task<IReadOnlyList<TaskListItemResponse>> MapListItemsAsync(
        IReadOnlyList<TaskItem> tasks,
        CancellationToken cancellationToken)
    {
        if (tasks.Count == 0)
        {
            return [];
        }

        var typeIds = tasks.Select(task => task.TypeId).Distinct().ToList();
        var types = (await _types.ListByIdsAsync(typeIds, cancellationToken).ConfigureAwait(false))
            .ToDictionary(type => type.Id);
        if (types.Count != typeIds.Count)
        {
            throw new NotFoundAppException("Task type was not found.");
        }

        var userIds = tasks.Select(TaskMappings.DisplayUserId).Distinct().ToList();
        var users = (await _users.ListByIdsAsync(userIds, cancellationToken).ConfigureAwait(false))
            .ToDictionary(user => user.Id);
        var items = new List<TaskListItemResponse>();
        foreach (var task in tasks)
        {
            var status = types[task.TypeId].Statuses.First(item => item.StatusId == task.StatusId);
            var displayUser = users[TaskMappings.DisplayUserId(task)];
            items.Add(TaskMappings.ToListItem(new TaskListItemMap(task, status, displayUser), _avatarUrls));
        }

        return items;
    }

    private async Task<TaskDetailResponse> MapDetailAsync(TaskAccessContext context, CancellationToken cancellationToken)
    {
        var taskType = await RequireTypeAsync(context.Task.TypeId, cancellationToken).ConfigureAwait(false);
        var status = taskType.Statuses.First(item => item.StatusId == context.Task.StatusId);
        var peopleIds = new HashSet<Guid> { context.Task.ReporterId };
        if (context.Task.AssigneeId is not null)
        {
            peopleIds.Add(context.Task.AssigneeId.Value);
        }

        foreach (var coauthor in context.Task.CoAuthors)
        {
            peopleIds.Add(coauthor.UserId);
        }

        foreach (var watcher in context.Task.Watchers)
        {
            peopleIds.Add(watcher.UserId);
        }

        var users = (await _users.ListByIdsAsync(peopleIds.ToList(), cancellationToken).ConfigureAwait(false))
            .ToDictionary(user => user.Id);
        var comments = await LoadLastCommentPageAsync(context.Task.Id, cancellationToken).ConfigureAwait(false);
        var check = context.ToCheck();
        var next = TaskWorkflow.AllowedNextStatuses(
            new TaskNextStatusQuery(taskType.Statuses.ToList(), taskType.Transitions.ToList(), context.Task.StatusId));
        return new TaskDetailResponse(
            context.Task.Id,
            context.Task.Title,
            context.Task.Description,
            new TaskProjectResponse(context.Project.Id, context.Project.Name),
            new TaskTypeSummaryResponse(taskType.Id, taskType.Name),
            TaskMappings.ToStatus(status),
            TaskMappings.ToPerson(users[context.Task.ReporterId], _avatarUrls),
            context.Task.AssigneeId is null ? null : TaskMappings.ToPerson(users[context.Task.AssigneeId.Value], _avatarUrls),
            context.Task.CoAuthors.Select(item => TaskMappings.ToPerson(users[item.UserId], _avatarUrls)).ToList(),
            context.Task.Watchers.Select(item => TaskMappings.ToPerson(users[item.UserId], _avatarUrls)).ToList(),
            context.Task.CreatedAt,
            context.Task.UpdatedAt,
            new TaskAllowedActionsResponse(
                TaskPermissions.CanEdit(check),
                TaskPermissions.CanAssign(check),
                TaskPermissions.CanChangeStatus(check),
                TaskPermissions.CanDeleteOrRestore(check) && !context.Task.IsDeleted,
                TaskPermissions.CanDeleteOrRestore(check) && context.Task.IsDeleted,
                TaskPermissions.CanComment(check),
                TaskPermissions.CanTake(check)),
            next.Select(TaskMappings.ToStatus).ToList(),
            comments);
    }

    private async Task<CommentListResponse> LoadLastCommentPageAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var total = await _comments.CountLiveAsync(taskId, cancellationToken).ConfigureAwait(false);
        var pageSize = TaskListRules.DefaultCommentPageSize;
        var page = total == 0 ? 1 : (int)Math.Ceiling(total / (double)pageSize);
        var list = await _comments.ListLiveAsync(new CommentListQuery(taskId, page, pageSize), cancellationToken)
            .ConfigureAwait(false);
        var authors = await _users.ListByIdsAsync(list.Items.Select(item => item.AuthorId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);
        var authorsById = authors.ToDictionary(user => user.Id);
        var items = list.Items
            .Where(item => authorsById.ContainsKey(item.AuthorId))
            .Select(item => TaskMappings.ToComment(new CommentMap(item, authorsById[item.AuthorId], _avatarUrls)))
            .ToList();
        return new CommentListResponse(items, page, pageSize, total);
    }

    private async Task RemoveExpiredKeysAsync(CancellationToken cancellationToken)
    {
        var removed = await _idempotency.RemoveExpiredAsync(_clock.UtcNow, cancellationToken).ConfigureAwait(false);
        if (removed > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<TaskType> RequireTypeAsync(Guid typeId, CancellationToken cancellationToken)
    {
        return await _types.GetByTypeIdAsync(typeId, cancellationToken).ConfigureAwait(false)
            ?? throw new NotFoundAppException("Task type was not found.");
    }

    private Task RecordAsync(TaskEventNotice notice, CancellationToken cancellationToken)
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

    private static void EnsureHasUpdateFields(UpdateTaskRequest body)
    {
        if (body.Title is null
            && body.Description is null
            && body.TypeId is null
            && body.AssigneeId is null
            && body.ClearAssignee is not true
            && body.CoAuthorIds is null
            && body.WatcherIds is null)
        {
            throw new ValidationAppException("body", "At least one field is required.");
        }
    }

    private static object BuildUpdatedPayload(TaskItem task, Guid? previousAssignee)
    {
        return new
        {
            title = task.Title,
            description = task.Description,
            typeId = task.TypeId,
            previousAssigneeId = previousAssignee,
            assigneeId = task.AssigneeId,
            coAuthorIds = task.CoAuthors.Select(item => item.UserId).ToList(),
            watcherIds = task.Watchers.Select(item => item.UserId).ToList(),
        };
    }
}

internal sealed record PreparedTaskCreate(
    ProjectAccessContext Project,
    TaskType TaskType,
    TaskTypeStatus InitialStatus,
    string Title,
    string? Description,
    Guid? AssigneeId,
    IReadOnlyList<Guid> CoAuthorIds,
    IReadOnlyList<Guid> WatcherIds,
    CreateTaskFingerprint Fingerprint);

internal sealed record IdempotencyReplay(IdempotencyKey Existing, string RequestHash);

internal sealed record TaskCreateInsert(PreparedTaskCreate Prepared, string Key, string Hash);

internal sealed record TaskFieldUpdate(TaskAccessContext Context, UpdateTaskRequest Body);

internal sealed record TaskTypeChange(TaskAccessContext Context, Guid TypeId);

internal sealed record TaskPeopleMembership(
    Guid ProjectId,
    Guid? AssigneeId,
    IReadOnlyList<Guid> CoAuthorIds,
    IReadOnlyList<Guid> WatcherIds);

internal sealed record TaskEventNotice(TaskAccessContext Context, string EventType, object Payload);

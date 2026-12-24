using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Application.Projects;

/// <summary>
/// Reads and configures project task types, statuses, and transitions.
/// </summary>
public sealed class TaskTypeService
{
    private readonly ITaskTypeRepository _types;
    private readonly ITaskExistenceChecker _tasks;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ProjectAccessService _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskTypeService"/> class.
    /// </summary>
    public TaskTypeService(
        ITaskTypeRepository types,
        ITaskExistenceChecker tasks,
        IUnitOfWork unitOfWork,
        IClock clock,
        ProjectAccessService access)
    {
        _types = types;
        _tasks = tasks;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _access = access;
    }

    /// <summary>
    /// Lists types of a visible live project.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Types with workflow.</returns>
    public async Task<IEnumerable<TaskTypeResponse>> ListAsync(Guid projectId, CancellationToken cancellationToken)
    {
        await _access.RequireVisibleLiveProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        var types = await _types.ListByProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        return types.Select(ProjectMappings.ToTaskType).ToList();
    }

    /// <summary>
    /// Returns a type of a visible live project.
    /// </summary>
    /// <param name="key"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The type with workflow.</returns>
    public async Task<TaskTypeResponse> GetAsync(TaskTypeRoute key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        await _access.RequireVisibleLiveProjectAsync(key.ProjectId, cancellationToken).ConfigureAwait(false);
        var taskType = await RequireTypeAsync(key, cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToTaskType(taskType);
    }

    /// <summary>
    /// Creates a type and copies the global default workflow into it.
    /// </summary>
    /// <param name="command"><see cref="CreateTaskTypeCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created type.</returns>
    public async Task<TaskTypeResponse> CreateAsync(CreateTaskTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireConfigureAsync(command.ProjectId, cancellationToken).ConfigureAwait(false);
        var name = ProjectInputValidator.RequireTypeName(command.Body.Name);
        var description = ProjectInputValidator.OptionalTypeDescription(command.Body.Description);
        await EnsureTypeNameAvailableAsync(
            new TypeNameCheck(context.Project.Id, name, ExcludeTypeId: null),
            cancellationToken).ConfigureAwait(false);

        var now = _clock.UtcNow;
        var taskType = ProjectService.CreateTypeWithDefaultWorkflow(
            new NewTaskTypeSpec(context.Project.Id, name, description, now));
        await _types.AddAsync(taskType, cancellationToken).ConfigureAwait(false);
        context.Project.UpdatedAt = now;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToTaskType(taskType);
    }

    /// <summary>
    /// Updates a type name, description, or active flag.
    /// </summary>
    /// <param name="command"><see cref="UpdateTaskTypeCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated type.</returns>
    public async Task<TaskTypeResponse> UpdateAsync(UpdateTaskTypeCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Key);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireConfigureAsync(command.Key.ProjectId, cancellationToken).ConfigureAwait(false);
        var taskType = await RequireTypeAsync(command.Key, cancellationToken).ConfigureAwait(false);

        if (command.Body.Name is null && command.Body.Description is null && command.Body.IsActive is null)
        {
            throw new ValidationAppException("body", "At least one of name, description, or isActive is required.");
        }

        if (command.Body.Name is not null)
        {
            var name = ProjectInputValidator.RequireTypeName(command.Body.Name);
            await EnsureTypeNameAvailableAsync(
                new TypeNameCheck(context.Project.Id, name, taskType.Id),
                cancellationToken).ConfigureAwait(false);
            taskType.Name = name;
            taskType.NameNormalized = TaskTypeNameRules.Normalize(name);
        }

        if (command.Body.Description is not null)
        {
            taskType.Description = ProjectInputValidator.OptionalTypeDescription(command.Body.Description);
        }

        if (command.Body.IsActive is not null)
        {
            taskType.IsActive = command.Body.IsActive.Value;
        }

        var now = _clock.UtcNow;
        taskType.UpdatedAt = now;
        context.Project.UpdatedAt = now;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToTaskType(taskType);
    }

    /// <summary>
    /// Deletes a type that has no live tasks.
    /// </summary>
    /// <param name="key"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the type is deleted.</returns>
    public async Task DeleteAsync(TaskTypeRoute key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var context = await _access.RequireConfigureAsync(key.ProjectId, cancellationToken).ConfigureAwait(false);
        var taskType = await RequireTypeAsync(key, cancellationToken).ConfigureAwait(false);
        if (await _tasks.HasLiveTasksForTypeAsync(taskType.Id, cancellationToken).ConfigureAwait(false))
        {
            throw new ConflictAppException("Cannot delete a type that has tasks. Deactivate the type instead.");
        }

        _types.RemoveTransitions(taskType.Transitions.ToList());
        foreach (var status in taskType.Statuses.ToList())
        {
            _types.RemoveStatus(status);
        }

        _types.Remove(taskType);
        context.Project.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Lists statuses of a type.
    /// </summary>
    /// <param name="key"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Statuses ordered by display order.</returns>
    public async Task<IEnumerable<TaskTypeStatusResponse>> ListStatusesAsync(
        TaskTypeRoute key,
        CancellationToken cancellationToken)
    {
        var taskType = await GetAsync(key, cancellationToken).ConfigureAwait(false);
        return taskType.Statuses;
    }

    /// <summary>
    /// Adds a status to a type.
    /// </summary>
    /// <param name="command"><see cref="CreateTaskTypeStatusCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created status.</returns>
    public async Task<TaskTypeStatusResponse> CreateStatusAsync(
        CreateTaskTypeStatusCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Key);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireConfigureAsync(command.Key.ProjectId, cancellationToken).ConfigureAwait(false);
        var taskType = await RequireTypeAsync(command.Key, cancellationToken).ConfigureAwait(false);
        var name = ProjectInputValidator.RequireStatusName(command.Body.Name);
        EnsureStatusNameAvailable(new StatusNameCheck(taskType, name, ExcludeStatusId: null));

        var isInitial = command.Body.IsInitial ?? false;
        if (!isInitial && taskType.Statuses.All(status => !status.IsInitial))
        {
            throw new ValidationAppException("isInitial", "A type must have an initial status.");
        }

        var status = new TaskTypeStatus
        {
            TaskTypeId = taskType.Id,
            StatusId = Guid.NewGuid(),
            Name = name,
            NameNormalized = TaskTypeNameRules.Normalize(name),
            Order = command.Body.Order ?? NextOrder(taskType),
            IsInitial = isInitial,
            IsFinal = command.Body.IsFinal ?? false,
        };

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                if (isInitial)
                {
                    ClearInitialFlags(taskType);
                    await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                }

                await _types.AddStatusAsync(status, ct).ConfigureAwait(false);
                taskType.Statuses.Add(status);
                Touch(new WorkflowTouch(taskType, context.Project));
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToStatus(status);
    }

    /// <summary>
    /// Updates a status.
    /// </summary>
    /// <param name="command"><see cref="UpdateTaskTypeStatusCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated status.</returns>
    public async Task<TaskTypeStatusResponse> UpdateStatusAsync(
        UpdateTaskTypeStatusCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Key);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireConfigureAsync(command.Key.ProjectId, cancellationToken).ConfigureAwait(false);
        var taskType = await RequireTypeAsync(
            new TaskTypeRoute(command.Key.ProjectId, command.Key.TypeId),
            cancellationToken).ConfigureAwait(false);
        var status = RequireStatus(taskType, command.Key.StatusId);

        if (command.Body.Name is not null)
        {
            var name = ProjectInputValidator.RequireStatusName(command.Body.Name);
            EnsureStatusNameAvailable(new StatusNameCheck(taskType, name, status.StatusId));
            status.Name = name;
            status.NameNormalized = TaskTypeNameRules.Normalize(name);
        }

        if (command.Body.Order is not null)
        {
            status.Order = command.Body.Order.Value;
        }

        if (command.Body.IsFinal is not null)
        {
            status.IsFinal = command.Body.IsFinal.Value;
        }

        if (command.Body.IsInitial is true)
        {
            await _unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    ClearInitialFlags(taskType);
                    await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                    status.IsInitial = true;
                    Touch(new WorkflowTouch(taskType, context.Project));
                    await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
                },
                cancellationToken).ConfigureAwait(false);
            return ProjectMappings.ToStatus(status);
        }

        if (command.Body.IsInitial is false)
        {
            ApplyInitialFlag(new InitialStatusChange(taskType, status, IsInitial: false));
        }

        Touch(new WorkflowTouch(taskType, context.Project));
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToStatus(status);
    }

    /// <summary>
    /// Deletes a status that has no live tasks.
    /// </summary>
    /// <param name="key"><see cref="TaskTypeStatusRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the status is deleted.</returns>
    public async Task DeleteStatusAsync(TaskTypeStatusRoute key, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        var context = await _access.RequireConfigureAsync(key.ProjectId, cancellationToken).ConfigureAwait(false);
        var taskType = await RequireTypeAsync(new TaskTypeRoute(key.ProjectId, key.TypeId), cancellationToken)
            .ConfigureAwait(false);
        var status = RequireStatus(taskType, key.StatusId);
        if (await _tasks.HasLiveTasksForStatusAsync(
                new TaskStatusUsageQuery(taskType.Id, status.StatusId),
                cancellationToken).ConfigureAwait(false))
        {
            throw new ConflictAppException("Cannot delete a status that has tasks.");
        }

        if (taskType.Statuses.Count <= 1)
        {
            throw new ConflictAppException("A type must keep at least one status.");
        }

        if (status.IsInitial && taskType.Statuses.Count(item => item.IsInitial) == 1)
        {
            throw new ConflictAppException("Cannot delete the only initial status.");
        }

        var related = taskType.Transitions
            .Where(transition => transition.FromStatusId == status.StatusId || transition.ToStatusId == status.StatusId)
            .ToList();
        _types.RemoveTransitions(related);
        _types.RemoveStatus(status);
        Touch(new WorkflowTouch(taskType, context.Project));
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Lists transitions of a type.
    /// </summary>
    /// <param name="key"><see cref="TaskTypeRoute"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Allowed transitions.</returns>
    public async Task<IEnumerable<TaskTypeTransitionResponse>> ListTransitionsAsync(
        TaskTypeRoute key,
        CancellationToken cancellationToken)
    {
        var taskType = await GetAsync(key, cancellationToken).ConfigureAwait(false);
        return taskType.Transitions;
    }

    /// <summary>
    /// Replaces the transition set of a type. Existing task statuses are left unchanged.
    /// </summary>
    /// <param name="command"><see cref="ReplaceTaskTypeTransitionsCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The stored transitions.</returns>
    public async Task<IEnumerable<TaskTypeTransitionResponse>> ReplaceTransitionsAsync(
        ReplaceTaskTypeTransitionsCommand command,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Key);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireConfigureAsync(command.Key.ProjectId, cancellationToken).ConfigureAwait(false);
        var taskType = await RequireTypeAsync(command.Key, cancellationToken).ConfigureAwait(false);
        var requested = command.Body.Transitions
            ?? throw new ValidationAppException("transitions", "Transitions are required.");

        var statusIds = taskType.Statuses.Select(status => status.StatusId).ToHashSet();
        var unique = new HashSet<(Guid From, Guid To)>();
        var replacements = new List<TaskTypeTransition>();
        foreach (var item in requested)
        {
            if (!statusIds.Contains(item.FromStatusId) || !statusIds.Contains(item.ToStatusId))
            {
                throw new ValidationAppException("transitions", "Each transition must reference statuses of this type.");
            }

            if (item.FromStatusId == item.ToStatusId)
            {
                throw new ValidationAppException("transitions", "A transition cannot target the same status.");
            }

            if (!unique.Add((item.FromStatusId, item.ToStatusId)))
            {
                throw new ValidationAppException("transitions", "Transitions must be unique.");
            }

            replacements.Add(new TaskTypeTransition
            {
                TaskTypeId = taskType.Id,
                FromStatusId = item.FromStatusId,
                ToStatusId = item.ToStatusId,
            });
        }

        _types.RemoveTransitions(taskType.Transitions.ToList());
        foreach (var transition in replacements)
        {
            await _types.AddTransitionAsync(transition, cancellationToken).ConfigureAwait(false);
        }

        Touch(new WorkflowTouch(taskType, context.Project));
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return replacements
            .Select(transition => new TaskTypeTransitionResponse(transition.FromStatusId, transition.ToStatusId))
            .ToList();
    }

    private async Task<TaskType> RequireTypeAsync(TaskTypeRoute key, CancellationToken cancellationToken)
    {
        return await _types.GetByIdAsync(new TaskTypeKey(key.ProjectId, key.TypeId), cancellationToken)
            .ConfigureAwait(false)
            ?? throw new NotFoundAppException("Task type was not found.");
    }

    private async Task EnsureTypeNameAvailableAsync(TypeNameCheck check, CancellationToken cancellationToken)
    {
        var existing = await _types.GetByNormalizedNameAsync(
            new TaskTypeNameQuery(check.ProjectId, TaskTypeNameRules.Normalize(check.Name)),
            cancellationToken).ConfigureAwait(false);
        if (existing is not null && existing.Id != check.ExcludeTypeId)
        {
            throw new ConflictAppException("A type with this name already exists in the project.");
        }
    }

    private static void EnsureStatusNameAvailable(StatusNameCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);
        var normalized = TaskTypeNameRules.Normalize(check.Name);
        var taken = check.TaskType.Statuses.Any(status =>
            status.StatusId != check.ExcludeStatusId
            && string.Equals(status.NameNormalized, normalized, StringComparison.Ordinal));
        if (taken)
        {
            throw new ConflictAppException("A status with this name already exists on the type.");
        }
    }

    private static TaskTypeStatus RequireStatus(TaskType taskType, Guid statusId)
    {
        return taskType.Statuses.FirstOrDefault(status => status.StatusId == statusId)
            ?? throw new NotFoundAppException("Status was not found.");
    }

    private static void ClearInitialFlags(TaskType taskType)
    {
        foreach (var status in taskType.Statuses)
        {
            status.IsInitial = false;
        }
    }

    private static void ApplyInitialFlag(InitialStatusChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        if (change.Status.IsInitial && change.TaskType.Statuses.Count(item => item.IsInitial) == 1)
        {
            throw new ConflictAppException("A type must keep an initial status.");
        }

        change.Status.IsInitial = false;
    }

    private static int NextOrder(TaskType taskType)
    {
        return taskType.Statuses.Count == 0 ? 0 : taskType.Statuses.Max(status => status.Order) + 1;
    }

    private void Touch(WorkflowTouch touch)
    {
        ArgumentNullException.ThrowIfNull(touch);
        var now = _clock.UtcNow;
        touch.TaskType.UpdatedAt = now;
        touch.Project.UpdatedAt = now;
    }
}

/// <summary>
/// Type-name uniqueness check within a project.
/// </summary>
/// <param name="ProjectId">Project identifier.</param>
/// <param name="Name">Candidate name.</param>
/// <param name="ExcludeTypeId">Type to ignore on update.</param>
internal sealed record TypeNameCheck(Guid ProjectId, string Name, Guid? ExcludeTypeId);

/// <summary>
/// Status-name uniqueness check within a type.
/// </summary>
/// <param name="TaskType"><see cref="TaskType"/>.</param>
/// <param name="Name">Candidate status name.</param>
/// <param name="ExcludeStatusId">Status to ignore on update.</param>
internal sealed record StatusNameCheck(TaskType TaskType, string Name, Guid? ExcludeStatusId);

/// <summary>
/// Initial-status flag change.
/// </summary>
/// <param name="TaskType"><see cref="TaskType"/>.</param>
/// <param name="Status"><see cref="TaskTypeStatus"/>.</param>
/// <param name="IsInitial">Requested initial flag.</param>
internal sealed record InitialStatusChange(TaskType TaskType, TaskTypeStatus Status, bool IsInitial);

/// <summary>
/// Type and project timestamps to refresh after a workflow change.
/// </summary>
/// <param name="TaskType"><see cref="TaskType"/>.</param>
/// <param name="Project"><see cref="Project"/>.</param>
internal sealed record WorkflowTouch(TaskType TaskType, Project Project);

using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.Application.Projects;

/// <summary>
/// Creates, lists, updates, soft-deletes, and restores projects.
/// </summary>
public sealed class ProjectService
{
    private readonly IProjectRepository _projects;
    private readonly ITaskTypeRepository _types;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ProjectAccessService _access;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectService"/> class.
    /// </summary>
    public ProjectService(
        IProjectRepository projects,
        ITaskTypeRepository types,
        IUnitOfWork unitOfWork,
        IClock clock,
        ProjectAccessService access)
    {
        _projects = projects;
        _types = types;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _access = access;
    }

    /// <summary>
    /// Creates a project, makes the caller owner, and adds the default Task type with copied workflow.
    /// </summary>
    /// <param name="request"><see cref="CreateProjectRequest"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The created project.</returns>
    public async Task<ProjectResponse> CreateAsync(CreateProjectRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var actor = await _access.RequireUserAsync(cancellationToken).ConfigureAwait(false);
        if (!ProjectPermissions.CanCreateProject(actor))
        {
            throw new ForbiddenAppException();
        }

        var name = ProjectInputValidator.RequireProjectName(request.Name);
        await EnsureLiveNameAvailableAsync(new LiveNameCheck(name, ExcludeProjectId: null), cancellationToken)
            .ConfigureAwait(false);

        var now = _clock.UtcNow;
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = name,
            NameNormalized = ProjectNameRules.Normalize(name),
            CreatedAt = now,
            UpdatedAt = now,
        };
        var owner = new ProjectMember
        {
            ProjectId = project.Id,
            UserId = actor.Id,
            Role = ProjectRole.Owner,
            CreatedAt = now,
        };
        var defaultType = CreateTypeWithDefaultWorkflow(
            new NewTaskTypeSpec(project.Id, TaskTypeNameRules.DefaultTypeName, Description: null, now));

        await _unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                await _projects.AddAsync(project, ct).ConfigureAwait(false);
                await _projects.AddMemberAsync(owner, ct).ConfigureAwait(false);
                await _types.AddAsync(defaultType, ct).ConfigureAwait(false);
                await _unitOfWork.SaveChangesAsync(ct).ConfigureAwait(false);
            },
            cancellationToken).ConfigureAwait(false);

        return ProjectMappings.ToProject(project);
    }

    /// <summary>
    /// Lists live projects visible to the caller.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>Member projects, or all live projects for a system administrator.</returns>
    public async Task<IEnumerable<ProjectResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var actor = await _access.RequireUserAsync(cancellationToken).ConfigureAwait(false);
        Guid? memberFilter = ProjectPermissions.CanListAllProjects(actor) ? null : actor.Id;
        var projects = await _projects.ListLiveAsync(memberFilter, cancellationToken).ConfigureAwait(false);
        return projects.Select(ProjectMappings.ToProject).ToList();
    }

    /// <summary>
    /// Returns a live project visible to the caller.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The project.</returns>
    public async Task<ProjectResponse> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var context = await _access.RequireVisibleLiveProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToProject(context.Project);
    }

    /// <summary>
    /// Updates a live project's name.
    /// </summary>
    /// <param name="command"><see cref="UpdateProjectCommand"/>.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The updated project.</returns>
    public async Task<ProjectResponse> UpdateAsync(UpdateProjectCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Body);
        var context = await _access.RequireUpdateAsync(command.ProjectId, cancellationToken).ConfigureAwait(false);
        var name = ProjectInputValidator.RequireProjectName(command.Body.Name);
        await EnsureLiveNameAvailableAsync(new LiveNameCheck(name, context.Project.Id), cancellationToken)
            .ConfigureAwait(false);

        context.Project.Name = name;
        context.Project.NameNormalized = ProjectNameRules.Normalize(name);
        context.Project.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToProject(context.Project);
    }

    /// <summary>
    /// Soft-deletes a project. Only the owner may delete it.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when the project is hidden.</returns>
    public async Task DeleteAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var context = await _access.RequireOwnerAsync(projectId, cancellationToken).ConfigureAwait(false);
        var now = _clock.UtcNow;
        context.Project.DeletedAt = now;
        context.Project.UpdatedAt = now;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Restores a soft-deleted project.
    /// </summary>
    /// <param name="projectId">Project identifier.</param>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>The restored project.</returns>
    public async Task<ProjectResponse> RestoreAsync(Guid projectId, CancellationToken cancellationToken)
    {
        var context = await _access.RequireRestorableProjectAsync(projectId, cancellationToken).ConfigureAwait(false);
        await EnsureLiveNameAvailableAsync(new LiveNameCheck(context.Project.Name, context.Project.Id), cancellationToken)
            .ConfigureAwait(false);

        context.Project.DeletedAt = null;
        context.Project.UpdatedAt = _clock.UtcNow;
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return ProjectMappings.ToProject(context.Project);
    }

    internal static TaskType CreateTypeWithDefaultWorkflow(NewTaskTypeSpec spec)
    {
        ArgumentNullException.ThrowIfNull(spec);
        var taskType = new TaskType
        {
            Id = Guid.NewGuid(),
            ProjectId = spec.ProjectId,
            Name = spec.Name,
            NameNormalized = TaskTypeNameRules.Normalize(spec.Name),
            Description = spec.Description,
            IsActive = true,
            CreatedAt = spec.Now,
            UpdatedAt = spec.Now,
        };
        var workflow = DefaultWorkflow.CopyTo(taskType.Id);
        foreach (var status in workflow.Statuses)
        {
            taskType.Statuses.Add(status);
        }

        foreach (var transition in workflow.Transitions)
        {
            taskType.Transitions.Add(transition);
        }

        return taskType;
    }

    private async Task EnsureLiveNameAvailableAsync(LiveNameCheck check, CancellationToken cancellationToken)
    {
        var existing = await _projects.GetLiveByNormalizedNameAsync(
            ProjectNameRules.Normalize(check.Name),
            cancellationToken).ConfigureAwait(false);
        if (existing is not null && existing.Id != check.ExcludeProjectId)
        {
            throw new ConflictAppException("A live project with this name already exists.");
        }
    }
}

/// <summary>
/// Live-name uniqueness check.
/// </summary>
/// <param name="Name">Candidate name.</param>
/// <param name="ExcludeProjectId">Project to ignore, used on update and restore.</param>
internal sealed record LiveNameCheck(string Name, Guid? ExcludeProjectId);

/// <summary>
/// Inputs used to create a type with the default workflow.
/// </summary>
/// <param name="ProjectId">Owning project.</param>
/// <param name="Name">Type name.</param>
/// <param name="Description">Optional description.</param>
/// <param name="Now">UTC timestamp.</param>
internal sealed record NewTaskTypeSpec(Guid ProjectId, string Name, string? Description, DateTimeOffset Now);

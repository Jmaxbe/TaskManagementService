using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Projects;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for type and status delete conflicts when live tasks exist.
/// </summary>
public sealed class TaskTypeServiceTests
{
    /// <summary>
    /// Deleting a type returns 409 when the live-task checker reports usage.
    /// </summary>
    [Fact]
    public async Task DeleteAsync_WhenTypeHasLiveTasks_ThrowsConflict()
    {
        var harness = await TaskTypeHarness.CreateAsync(hasLiveTasks: true);
        var type = Assert.Single(harness.Types.Items);

        var exception = await Assert.ThrowsAsync<ConflictAppException>(
            () => harness.TypesService.DeleteAsync(
                new TaskTypeRoute(harness.ProjectId, type.Id),
                CancellationToken.None));
        Assert.Contains("live tasks", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Single(harness.Types.Items);
    }

    /// <summary>
    /// Deleting a status returns 409 when the live-task checker reports usage.
    /// </summary>
    [Fact]
    public async Task DeleteStatusAsync_WhenStatusHasLiveTasks_ThrowsConflict()
    {
        var harness = await TaskTypeHarness.CreateAsync(hasLiveTasks: true);
        var type = Assert.Single(harness.Types.Items);
        var status = type.Statuses.First(item => item.Name == DefaultWorkflow.InProgressStatusName);

        var exception = await Assert.ThrowsAsync<ConflictAppException>(
            () => harness.TypesService.DeleteStatusAsync(
                new TaskTypeStatusRoute(harness.ProjectId, type.Id, status.StatusId),
                CancellationToken.None));
        Assert.Contains("live tasks", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(type.Statuses, item => item.StatusId == status.StatusId);
    }
}

/// <summary>
/// Fixture for task-type service tests.
/// </summary>
internal sealed class TaskTypeHarness
{
    private TaskTypeHarness(
        TaskTypeService typesService,
        FakeTaskTypeRepository types,
        Guid projectId)
    {
        TypesService = typesService;
        Types = types;
        ProjectId = projectId;
    }

    public TaskTypeService TypesService { get; }

    public FakeTaskTypeRepository Types { get; }

    public Guid ProjectId { get; }

    public static async Task<TaskTypeHarness> CreateAsync(bool hasLiveTasks)
    {
        var projectHarness = ProjectServiceHarness.Create(canCreateProjects: true);
        var created = await projectHarness.Service.CreateAsync(
            new CreateProjectRequest("Workflow"),
            CancellationToken.None);
        var users = new FakeUserRepository(projectHarness.Actor);
        var access = new ProjectAccessService(
            new UserAccessService(users, new FakeCurrentUser(projectHarness.Actor.Id)),
            projectHarness.Projects);
        var typesService = new TaskTypeService(
            projectHarness.Types,
            new FakeTaskExistenceChecker(hasLiveTasks),
            new FakeUnitOfWork(),
            new FakeClock(),
            access);
        return new TaskTypeHarness(typesService, projectHarness.Types, created.Id);
    }
}

internal sealed class FakeTaskExistenceChecker : ITaskExistenceChecker
{
    private readonly bool _hasLiveTasks;

    public FakeTaskExistenceChecker(bool hasLiveTasks)
    {
        _hasLiveTasks = hasLiveTasks;
    }

    public Task<bool> HasLiveTasksForTypeAsync(Guid typeId, CancellationToken cancellationToken)
    {
        _ = typeId;
        _ = cancellationToken;
        return Task.FromResult(_hasLiveTasks);
    }

    public Task<bool> HasLiveTasksForStatusAsync(TaskStatusUsageQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        _ = cancellationToken;
        return Task.FromResult(_hasLiveTasks);
    }
}

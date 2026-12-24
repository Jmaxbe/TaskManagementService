using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Application.Projects;
using Tasks.Api.Application.Users;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for project creation, unique live names, and default workflow copy.
/// </summary>
public sealed class ProjectServiceTests
{
    /// <summary>
    /// Creating a project stores the owner membership and copies the default Task workflow.
    /// </summary>
    [Fact]
    public async Task CreateAsync_CreatesOwnerAndDefaultTypeWorkflow()
    {
        var harness = ProjectServiceHarness.Create(canCreateProjects: true);

        var created = await harness.Service.CreateAsync(new CreateProjectRequest("Platform"), CancellationToken.None);

        Assert.Equal("Platform", created.Name);
        var owner = Assert.Single(harness.Projects.Members);
        Assert.Equal(harness.Actor.Id, owner.UserId);
        Assert.Equal(ProjectRole.Owner, owner.Role);

        var type = Assert.Single(harness.Types.Items);
        Assert.Equal(TaskTypeNameRules.DefaultTypeName, type.Name);
        Assert.Equal(3, type.Statuses.Count);
        Assert.Equal(4, type.Transitions.Count);
        Assert.Contains(type.Statuses, status => status.Name == DefaultWorkflow.NewStatusName && status.IsInitial);
        Assert.Contains(type.Statuses, status => status.Name == DefaultWorkflow.DoneStatusName && status.IsFinal);
    }

    /// <summary>
    /// A second live project cannot reuse a name that differs only by case.
    /// </summary>
    [Fact]
    public async Task CreateAsync_RejectsDuplicateLiveNameIgnoringCase()
    {
        var harness = ProjectServiceHarness.Create(canCreateProjects: true);
        await harness.Service.CreateAsync(new CreateProjectRequest("Alpha"), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ConflictAppException>(
            () => harness.Service.CreateAsync(new CreateProjectRequest("ALPHA"), CancellationToken.None));
        Assert.Contains("already exists", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// A caller without CanCreateProjects cannot create a project.
    /// </summary>
    [Fact]
    public async Task CreateAsync_ForbidsUserWithoutPermission()
    {
        var harness = ProjectServiceHarness.Create(canCreateProjects: false);

        await Assert.ThrowsAsync<ForbiddenAppException>(
            () => harness.Service.CreateAsync(new CreateProjectRequest("Denied"), CancellationToken.None));
    }

    /// <summary>
    /// Soft-deleted names can be reused by a new live project.
    /// </summary>
    [Fact]
    public async Task CreateAsync_AllowsNameOfSoftDeletedProject()
    {
        var harness = ProjectServiceHarness.Create(canCreateProjects: true);
        var created = await harness.Service.CreateAsync(new CreateProjectRequest("Reusable"), CancellationToken.None);
        await harness.Service.DeleteAsync(created.Id, CancellationToken.None);

        var reused = await harness.Service.CreateAsync(new CreateProjectRequest("reusable"), CancellationToken.None);
        Assert.Equal("reusable", reused.Name);
    }

    /// <summary>
    /// A system administrator can create a project without CanCreateProjects.
    /// </summary>
    [Fact]
    public async Task CreateAsync_AllowsSystemAdmin()
    {
        var harness = ProjectServiceHarness.Create(canCreateProjects: false, isSystemAdmin: true);

        var created = await harness.Service.CreateAsync(new CreateProjectRequest("AdminProject"), CancellationToken.None);
        Assert.Equal("AdminProject", created.Name);
        Assert.Equal(ProjectRole.Owner, Assert.Single(harness.Projects.Members).Role);
    }

    /// <summary>
    /// Restoring a project fails when another live project already uses the name.
    /// </summary>
    [Fact]
    public async Task RestoreAsync_WhenLiveNameTaken_ThrowsConflict()
    {
        var harness = ProjectServiceHarness.Create(canCreateProjects: true);
        var original = await harness.Service.CreateAsync(new CreateProjectRequest("RestoreMe"), CancellationToken.None);
        await harness.Service.DeleteAsync(original.Id, CancellationToken.None);
        await harness.Service.CreateAsync(new CreateProjectRequest("restoreme"), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictAppException>(
            () => harness.Service.RestoreAsync(original.Id, CancellationToken.None));
    }
}

/// <summary>
/// In-memory project service fixture.
/// </summary>
internal sealed class ProjectServiceHarness
{
    private ProjectServiceHarness(
        ProjectService service,
        FakeProjectRepository projects,
        FakeTaskTypeRepository types,
        User actor)
    {
        Service = service;
        Projects = projects;
        Types = types;
        Actor = actor;
    }

    public ProjectService Service { get; }

    public FakeProjectRepository Projects { get; }

    public FakeTaskTypeRepository Types { get; }

    public User Actor { get; }

    public static ProjectServiceHarness Create(bool canCreateProjects, bool isSystemAdmin = false)
    {
        var actor = new User
        {
            Id = Guid.NewGuid(),
            Email = "owner@example.com",
            IsActive = true,
            CanCreateProjects = canCreateProjects,
            IsSystemAdmin = isSystemAdmin,
            MustChangePassword = false,
        };
        var users = new FakeUserRepository(actor);
        var projects = new FakeProjectRepository();
        var types = new FakeTaskTypeRepository();
        var currentUser = new FakeCurrentUser(actor.Id);
        var access = new ProjectAccessService(new UserAccessService(users, currentUser), projects);
        var service = new ProjectService(projects, types, new FakeUnitOfWork(), new FakeClock(), access);
        return new ProjectServiceHarness(service, projects, types, actor);
    }
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public FakeCurrentUser(Guid userId)
    {
        UserId = userId;
    }

    public bool IsAuthenticated => true;

    public Guid UserId { get; }
}

internal sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; } = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(0);
    }

    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        return action(cancellationToken);
    }
}

internal sealed class FakeUserRepository : IUserRepository
{
    private readonly User _user;

    public FakeUserRepository(User user)
    {
        _user = user;
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(id == _user.Id ? _user : null);
    }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        _ = email;
        _ = cancellationToken;
        return Task.FromResult<User?>(null);
    }

    public Task<bool> AnySystemAdminAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(false);
    }

    public Task<int> CountActiveSystemAdminsAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(_user.IsSystemAdmin && _user.IsActive ? 1 : 0);
    }

    public void Remove(User user)
    {
        _ = user;
    }

    public Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<User>>([_user]);
    }

    public Task<IReadOnlyList<User>> SuggestAsync(UserSuggestQuery query, CancellationToken cancellationToken)
    {
        _ = query;
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<User>>([]);
    }

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        _ = user;
        _ = cancellationToken;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<User>> ListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        IReadOnlyList<User> result = ids.Contains(_user.Id) ? [_user] : [];
        return Task.FromResult(result);
    }
}

internal sealed class FakeProjectRepository : IProjectRepository
{
    public List<Project> Items { get; } = [];

    public List<ProjectMember> Members { get; } = [];

    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(Items.FirstOrDefault(project => project.Id == id));
    }

    public Task<IReadOnlyList<Project>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<Project>>(Items.Where(project => ids.Contains(project.Id)).ToList());
    }

    public Task<IReadOnlyList<ProjectMember>> ListMembersForUserAsync(
        UserProjectMembershipQuery query,
        CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<ProjectMember>>(
            Members.Where(member => member.UserId == query.UserId && query.ProjectIds.Contains(member.ProjectId)).ToList());
    }

    public Task<Project?> GetLiveByNormalizedNameAsync(string nameNormalized, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(Items.FirstOrDefault(
            project => project.DeletedAt is null && project.NameNormalized == nameNormalized));
    }

    public Task<IReadOnlyList<Project>> ListLiveAsync(Guid? memberUserId, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        IEnumerable<Project> query = Items.Where(project => project.DeletedAt is null);
        if (memberUserId is not null)
        {
            query = query.Where(project => Members.Any(member => member.ProjectId == project.Id && member.UserId == memberUserId));
        }

        return Task.FromResult<IReadOnlyList<Project>>(query.ToList());
    }

    public Task AddAsync(Project project, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Items.Add(project);
        return Task.CompletedTask;
    }

    public Task<ProjectMember?> GetMemberAsync(ProjectMemberKey key, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(Members.FirstOrDefault(
            member => member.ProjectId == key.ProjectId && member.UserId == key.UserId));
    }

    public Task<IReadOnlyList<ProjectMember>> ListMembersAsync(Guid projectId, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<ProjectMember>>(
            Members.Where(member => member.ProjectId == projectId).ToList());
    }

    public Task AddMemberAsync(ProjectMember member, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Members.Add(member);
        return Task.CompletedTask;
    }

    public void RemoveMember(ProjectMember member)
    {
        Members.Remove(member);
    }
}

internal sealed class FakeTaskTypeRepository : ITaskTypeRepository
{
    public List<TaskType> Items { get; } = [];

    public Task<TaskType?> GetByIdAsync(TaskTypeKey key, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(Items.FirstOrDefault(type => type.ProjectId == key.ProjectId && type.Id == key.TypeId));
    }

    public Task<TaskType?> GetByTypeIdAsync(Guid typeId, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(Items.FirstOrDefault(type => type.Id == typeId));
    }

    public Task<TaskType?> GetByNormalizedNameAsync(TaskTypeNameQuery query, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(Items.FirstOrDefault(
            type => type.ProjectId == query.ProjectId && type.NameNormalized == query.NameNormalized));
    }

    public Task<IReadOnlyList<TaskType>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<TaskType>>(Items.Where(type => type.ProjectId == projectId).ToList());
    }

    public Task<IReadOnlyList<TaskType>> ListByIdsAsync(IReadOnlyCollection<Guid> typeIds, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult<IReadOnlyList<TaskType>>(Items.Where(type => typeIds.Contains(type.Id)).ToList());
    }

    public Task AddAsync(TaskType taskType, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        Items.Add(taskType);
        return Task.CompletedTask;
    }

    public void Remove(TaskType taskType)
    {
        Items.Remove(taskType);
    }

    public Task AddStatusAsync(TaskTypeStatus status, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        var type = Items.First(item => item.Id == status.TaskTypeId);
        type.Statuses.Add(status);
        return Task.CompletedTask;
    }

    public void RemoveStatus(TaskTypeStatus status)
    {
        var type = Items.FirstOrDefault(item => item.Id == status.TaskTypeId);
        type?.Statuses.Remove(status);
    }

    public Task AddTransitionAsync(TaskTypeTransition transition, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        var type = Items.First(item => item.Id == transition.TaskTypeId);
        type.Transitions.Add(transition);
        return Task.CompletedTask;
    }

    public void RemoveTransitions(IEnumerable<TaskTypeTransition> transitions)
    {
        foreach (var transition in transitions.ToList())
        {
            var type = Items.FirstOrDefault(item => item.Id == transition.TaskTypeId);
            type?.Transitions.Remove(transition);
        }
    }
}

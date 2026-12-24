using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for projects, members, default types, and workflow.
/// </summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProjectsWorkflowIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly TasksApiWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectsWorkflowIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with PostgreSQL.</param>
    public ProjectsWorkflowIntegrationTests(TasksApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// A user without CanCreateProjects cannot create a project.
    /// </summary>
    [Fact]
    public async Task CreateProject_WithoutCanCreateProjects_ReturnsForbidden()
    {
        using var adminClient = _factory.CreateClient();
        using var userClient = _factory.CreateClient();
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, userClient, "Changed12"));

        using var response = await userClient.PostAsJsonAsync("/api/v1/projects", new { name = "Forbidden" });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// Covers create, default type workflow, members, unique names, soft delete, and restore.
    /// </summary>
    [Fact]
    public async Task Projects_CreateMembersDefaultWorkflowSoftDeleteRestore()
    {
        using var adminClient = _factory.CreateClient();
        using var ownerClient = _factory.CreateClient();
        using var memberClient = _factory.CreateClient();
        var owner = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));
        var member = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, memberClient, "Changed12"));

        var projectName = $"Project-{Guid.NewGuid():N}";
        using var createResponse = await ownerClient.PostAsJsonAsync("/api/v1/projects", new { name = projectName });
        var createBody = await createResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = JsonSerializer.Deserialize<ProjectDto>(createBody, JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(projectName, created.Name);
        using var createDocument = JsonDocument.Parse(createBody);
        Assert.False(createDocument.RootElement.TryGetProperty("typeId", out _));
        using var typesAfterCreate = await ownerClient.GetAsync($"/api/v1/projects/{created.Id}/types");
        Assert.Equal(HttpStatusCode.OK, typesAfterCreate.StatusCode);
        var createdTypes = await typesAfterCreate.Content.ReadFromJsonAsync<List<TaskTypeDto>>(JsonOptions);
        Assert.NotNull(createdTypes);
        Assert.Equal("Task", Assert.Single(createdTypes).Name);

        using var duplicateResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = projectName.ToUpperInvariant() });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);

        using var membersResponse = await ownerClient.GetAsync($"/api/v1/projects/{created.Id}/members");
        Assert.Equal(HttpStatusCode.OK, membersResponse.StatusCode);
        var members = await membersResponse.Content.ReadFromJsonAsync<List<MemberDto>>(JsonOptions);
        Assert.NotNull(members);
        var ownerMember = Assert.Single(members);
        Assert.Equal(owner.Id, ownerMember.UserId);
        Assert.Equal("Owner", ownerMember.Role);
        Assert.False(string.IsNullOrWhiteSpace(ownerMember.AvatarUrl));

        using var addResponse = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members",
            new { userId = member.Id, role = "Member" });
        Assert.Equal(HttpStatusCode.Created, addResponse.StatusCode);

        using var patchResponse = await ownerClient.PatchAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members/{member.Id}",
            new { role = "Viewer" });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var patched = await patchResponse.Content.ReadFromJsonAsync<MemberDto>(JsonOptions);
        Assert.NotNull(patched);
        Assert.Equal("Viewer", patched.Role);

        using var typesResponse = await memberClient.GetAsync($"/api/v1/projects/{created.Id}/types");
        Assert.Equal(HttpStatusCode.OK, typesResponse.StatusCode);
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskTypeDto>>(JsonOptions);
        Assert.NotNull(types);
        var defaultType = Assert.Single(types);
        Assert.Equal("Task", defaultType.Name);
        Assert.True(defaultType.IsActive);
        Assert.Equal(3, defaultType.Statuses.Count);
        Assert.Contains(defaultType.Statuses, status => status.Name == "New" && status.IsInitial);
        Assert.Contains(defaultType.Statuses, status => status.Name == "InProgress");
        Assert.Contains(defaultType.Statuses, status => status.Name == "Done" && status.IsFinal);
        Assert.Equal(4, defaultType.Transitions.Count);

        using var forbiddenType = await memberClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/types",
            new { name = "Bug" });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenType.StatusCode);

        using var deleteMember = await ownerClient.DeleteAsync($"/api/v1/projects/{created.Id}/members/{member.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteMember.StatusCode);

        using var hiddenFromMember = await memberClient.GetAsync($"/api/v1/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenFromMember.StatusCode);

        using var deleteProject = await ownerClient.DeleteAsync($"/api/v1/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteProject.StatusCode);

        using var listAfterDelete = await ownerClient.GetAsync("/api/v1/projects");
        var listed = await listAfterDelete.Content.ReadFromJsonAsync<List<ProjectDto>>(JsonOptions);
        Assert.NotNull(listed);
        Assert.DoesNotContain(listed, item => item.Id == created.Id);

        using var getDeleted = await ownerClient.GetAsync($"/api/v1/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeleted.StatusCode);

        using var restoreResponse = await ownerClient.PostAsync($"/api/v1/projects/{created.Id}/restore", content: null);
        Assert.Equal(HttpStatusCode.OK, restoreResponse.StatusCode);
        var restored = await restoreResponse.Content.ReadFromJsonAsync<ProjectDto>(JsonOptions);
        Assert.NotNull(restored);
        Assert.Equal(created.Id, restored.Id);

        using var getRestored = await ownerClient.GetAsync($"/api/v1/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getRestored.StatusCode);
    }

    /// <summary>
    /// SystemAdmin can create a project.
    /// </summary>
    [Fact]
    public async Task CreateProject_AsSystemAdmin_Succeeds()
    {
        using var adminClient = _factory.CreateClient();
        var tokens = await ApiTestHelpers.LoginAsync(
            adminClient,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);
        ApiTestHelpers.UseBearer(adminClient, tokens.AccessToken);

        using var response = await adminClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = $"Admin-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    /// <summary>
    /// Concurrent creates with the same live name return 409 rather than 500.
    /// </summary>
    [Fact]
    public async Task CreateProject_ConcurrentDuplicateName_ReturnsConflict()
    {
        using var adminClient = _factory.CreateClient();
        using var ownerClient = _factory.CreateClient();
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));

        var name = $"Race-{Guid.NewGuid():N}";
        var first = ownerClient.PostAsJsonAsync("/api/v1/projects", new { name });
        using var secondClient = _factory.CreateClient();
        secondClient.DefaultRequestHeaders.Authorization = ownerClient.DefaultRequestHeaders.Authorization;
        var second = secondClient.PostAsJsonAsync("/api/v1/projects", new { name });
        var responses = await Task.WhenAll(first, second);
        try
        {
            var statuses = responses.Select(response => response.StatusCode).ToArray();
            Assert.Contains(HttpStatusCode.Created, statuses);
            Assert.Contains(HttpStatusCode.Conflict, statuses);
            Assert.DoesNotContain(HttpStatusCode.InternalServerError, statuses);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    /// <summary>
    /// Covers admin delete denial, workflow permissions, ownership transfer, and restore name conflict.
    /// </summary>
    [Fact]
    public async Task Projects_PermissionsTransferAndRestoreNameConflict()
    {
        using var adminClient = _factory.CreateClient();
        using var ownerClient = _factory.CreateClient();
        using var adminMemberClient = _factory.CreateClient();
        using var memberClient = _factory.CreateClient();
        using var viewerClient = _factory.CreateClient();
        var owner = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));
        var projectAdmin = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, adminMemberClient, "Changed12"));
        var member = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, memberClient, "Changed12"));
        var viewer = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, viewerClient, "Changed12"));

        var projectName = $"Perm-{Guid.NewGuid():N}";
        using var createResponse = await ownerClient.PostAsJsonAsync("/api/v1/projects", new { name = projectName });
        var created = JsonSerializer.Deserialize<ProjectDto>(await createResponse.Content.ReadAsStringAsync(), JsonOptions);
        Assert.NotNull(created);

        using var addAdmin = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members",
            new { userId = projectAdmin.Id, role = "Admin" });
        Assert.Equal(HttpStatusCode.Created, addAdmin.StatusCode);
        using var addMember = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members",
            new { userId = member.Id, role = "Member" });
        Assert.Equal(HttpStatusCode.Created, addMember.StatusCode);
        using var addViewer = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members",
            new { userId = viewer.Id, role = "Viewer" });
        Assert.Equal(HttpStatusCode.Created, addViewer.StatusCode);

        using var adminDelete = await adminMemberClient.DeleteAsync($"/api/v1/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, adminDelete.StatusCode);

        using var typesResponse = await ownerClient.GetAsync($"/api/v1/projects/{created.Id}/types");
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskTypeDto>>(JsonOptions);
        Assert.NotNull(types);
        var defaultType = Assert.Single(types);
        var newStatus = Assert.Single(defaultType.Statuses, status => status.Name == "New");

        using var memberStatus = await memberClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/types/{defaultType.Id}/statuses",
            new { name = "Blocked" });
        Assert.Equal(HttpStatusCode.Forbidden, memberStatus.StatusCode);
        using var viewerTransition = await viewerClient.PutAsJsonAsync(
            $"/api/v1/projects/{created.Id}/types/{defaultType.Id}/transitions",
            new { transitions = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.Forbidden, viewerTransition.StatusCode);

        using var ownerReplace = await ownerClient.PutAsJsonAsync(
            $"/api/v1/projects/{created.Id}/types/{defaultType.Id}/transitions",
            new { transitions = new[] { new { fromStatusId = newStatus.StatusId, toStatusId = newStatus.StatusId } } });
        Assert.Equal(HttpStatusCode.BadRequest, ownerReplace.StatusCode);

        var inProgress = Assert.Single(defaultType.Statuses, status => status.Name == "InProgress");
        using var adminReplace = await adminMemberClient.PutAsJsonAsync(
            $"/api/v1/projects/{created.Id}/types/{defaultType.Id}/transitions",
            new
            {
                transitions = new[]
                {
                    new { fromStatusId = newStatus.StatusId, toStatusId = inProgress.StatusId },
                },
            });
        Assert.Equal(HttpStatusCode.OK, adminReplace.StatusCode);

        using var transfer = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/owner",
            new { userId = projectAdmin.Id });
        Assert.Equal(HttpStatusCode.OK, transfer.StatusCode);
        var newOwner = await transfer.Content.ReadFromJsonAsync<MemberDto>(JsonOptions);
        Assert.NotNull(newOwner);
        Assert.Equal(projectAdmin.Id, newOwner.UserId);
        Assert.Equal("Owner", newOwner.Role);

        using var membersResponse = await adminMemberClient.GetAsync($"/api/v1/projects/{created.Id}/members");
        var members = await membersResponse.Content.ReadFromJsonAsync<List<MemberDto>>(JsonOptions);
        Assert.NotNull(members);
        Assert.Contains(members, item => item.UserId == owner.Id && item.Role == "Admin");
        Assert.Contains(members, item => item.UserId == projectAdmin.Id && item.Role == "Owner");

        using var deleteProject = await adminMemberClient.DeleteAsync($"/api/v1/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteProject.StatusCode);

        using var recreate = await ownerClient.PostAsJsonAsync("/api/v1/projects", new { name = projectName });
        Assert.Equal(HttpStatusCode.Created, recreate.StatusCode);

        using var restoreConflict = await adminMemberClient.PostAsync(
            $"/api/v1/projects/{created.Id}/restore",
            content: null);
        Assert.Equal(HttpStatusCode.Conflict, restoreConflict.StatusCode);
    }

    /// <summary>
    /// Project list is membership-aware, rename is limited to Owner/Admin, and Member/Viewer cannot manage members.
    /// </summary>
    [Fact]
    public async Task Projects_ListRenameAndMemberManagementPermissions()
    {
        using var adminClient = _factory.CreateClient();
        using var ownerClient = _factory.CreateClient();
        using var memberClient = _factory.CreateClient();
        using var viewerClient = _factory.CreateClient();
        using var outsiderClient = _factory.CreateClient();
        var owner = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));
        var member = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, memberClient, "Changed12"));
        var viewer = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, viewerClient, "Changed12"));
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, outsiderClient, "Changed12"));

        var projectName = $"List-{Guid.NewGuid():N}";
        using var createResponse = await ownerClient.PostAsJsonAsync("/api/v1/projects", new { name = projectName });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ProjectDto>(JsonOptions);
        Assert.NotNull(created);

        using var addMember = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members",
            new { userId = member.Id, role = "Member" });
        Assert.Equal(HttpStatusCode.Created, addMember.StatusCode);
        using var addViewer = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members",
            new { userId = viewer.Id, role = "Viewer" });
        Assert.Equal(HttpStatusCode.Created, addViewer.StatusCode);

        using var memberList = await memberClient.GetAsync("/api/v1/projects");
        var memberProjects = await memberList.Content.ReadFromJsonAsync<List<ProjectDto>>(JsonOptions);
        Assert.NotNull(memberProjects);
        Assert.Contains(memberProjects, item => item.Id == created.Id);

        using var outsiderList = await outsiderClient.GetAsync("/api/v1/projects");
        var outsiderProjects = await outsiderList.Content.ReadFromJsonAsync<List<ProjectDto>>(JsonOptions);
        Assert.NotNull(outsiderProjects);
        Assert.DoesNotContain(outsiderProjects, item => item.Id == created.Id);

        var adminTokens = await ApiTestHelpers.LoginAsync(
            adminClient,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);
        ApiTestHelpers.UseBearer(adminClient, adminTokens.AccessToken);
        using var adminList = await adminClient.GetAsync("/api/v1/projects");
        var adminProjects = await adminList.Content.ReadFromJsonAsync<List<ProjectDto>>(JsonOptions);
        Assert.NotNull(adminProjects);
        Assert.Contains(adminProjects, item => item.Id == created.Id);

        var renamed = $"Renamed-{Guid.NewGuid():N}";
        using var ownerRename = await ownerClient.PutAsJsonAsync(
            $"/api/v1/projects/{created.Id}",
            new { name = renamed });
        Assert.Equal(HttpStatusCode.OK, ownerRename.StatusCode);
        var renamedProject = await ownerRename.Content.ReadFromJsonAsync<ProjectDto>(JsonOptions);
        Assert.NotNull(renamedProject);
        Assert.Equal(renamed, renamedProject.Name);

        using var otherProject = await ownerClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = $"Other-{Guid.NewGuid():N}" });
        var other = await otherProject.Content.ReadFromJsonAsync<ProjectDto>(JsonOptions);
        Assert.NotNull(other);
        using var duplicateRename = await ownerClient.PutAsJsonAsync(
            $"/api/v1/projects/{other.Id}",
            new { name = renamed.ToUpperInvariant() });
        Assert.Equal(HttpStatusCode.Conflict, duplicateRename.StatusCode);

        using var memberRename = await memberClient.PutAsJsonAsync(
            $"/api/v1/projects/{created.Id}",
            new { name = $"Member-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Forbidden, memberRename.StatusCode);
        using var viewerRename = await viewerClient.PutAsJsonAsync(
            $"/api/v1/projects/{created.Id}",
            new { name = $"Viewer-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Forbidden, viewerRename.StatusCode);

        using var memberAdd = await memberClient.PostAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members",
            new { userId = owner.Id, role = "Member" });
        Assert.Equal(HttpStatusCode.Forbidden, memberAdd.StatusCode);
        using var viewerPatch = await viewerClient.PatchAsJsonAsync(
            $"/api/v1/projects/{created.Id}/members/{member.Id}",
            new { role = "Admin" });
        Assert.Equal(HttpStatusCode.Forbidden, viewerPatch.StatusCode);
        using var memberDelete = await memberClient.DeleteAsync(
            $"/api/v1/projects/{created.Id}/members/{viewer.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, memberDelete.StatusCode);
    }

    private sealed record ProjectDto(Guid Id, string Name);

    private sealed record MemberDto(Guid UserId, string Role, string AvatarUrl);

    private sealed record TaskTypeDto(
        Guid Id,
        string Name,
        bool IsActive,
        List<StatusDto> Statuses,
        List<TransitionDto> Transitions);

    private sealed record StatusDto(Guid StatusId, string Name, bool IsInitial, bool IsFinal);

    private sealed record TransitionDto(Guid FromStatusId, Guid ToStatusId);
}

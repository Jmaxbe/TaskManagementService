using System.Net;
using System.Net.Http.Json;
using Npgsql;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for outbox writes in the same transaction as task changes.
/// </summary>
[Collection(ApiCollection.Name)]
[Trait("Category", "Integration")]
public sealed class EventOutboxIntegrationTests
{
    private readonly TasksApiWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventOutboxIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with PostgreSQL.</param>
    public EventOutboxIntegrationTests(TasksApiWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Verifies task and comment mutations write matching SyncOutbox and RabbitOutbox rows.
    /// </summary>
    [Fact]
    public async Task TaskMutations_WriteBothOutboxes()
    {
        var adminClient = _factory.CreateClient();
        var ownerClient = _factory.CreateClient();
        var owner = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));

        using var projectResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = $"Outbox-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Created, projectResponse.StatusCode);
        var project = await projectResponse.Content.ReadFromJsonAsync<TaskProjectDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(project);

        using var typesResponse = await ownerClient.GetAsync($"/api/v1/projects/{project.Id}/types");
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskWorkflowTypeDto>>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(types);
        var type = Assert.Single(types);
        var inProgress = type.Statuses.Single(status => status.Name == "InProgress");

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks")
        {
            Content = JsonContent.Create(new
            {
                projectId = project.Id,
                typeId = type.Id,
                title = "Outbox task",
                description = "events",
                assigneeId = owner.Id,
            }),
        };
        createRequest.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        using var createdResponse = await ownerClient.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(created);

        await AssertOutboxPairAsync(created.Id, "TaskCreated");
        await AssertOutboxPairAsync(created.Id, "TaskAssigned");

        using var patchResponse = await ownerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { title = "Outbox task updated" });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        await AssertOutboxPairAsync(created.Id, "TaskUpdated");

        using var unassignResponse = await ownerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}",
            new { clearAssignee = true });
        Assert.Equal(HttpStatusCode.OK, unassignResponse.StatusCode);
        await AssertOutboxPairAsync(created.Id, "TaskAssigned", minimumCount: 2);

        using var statusResponse = await ownerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/status",
            new { statusId = inProgress.StatusId });
        Assert.Equal(HttpStatusCode.OK, statusResponse.StatusCode);
        await AssertOutboxPairAsync(created.Id, "TaskStatusChanged");

        using var commentResponse = await ownerClient.PostAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/comments",
            new { body = "Outbox comment" });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<CommentDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(comment);
        await AssertOutboxPairAsync(created.Id, "CommentAdded");

        using var commentPatch = await ownerClient.PatchAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/comments/{comment.Id}",
            new { body = "Outbox comment updated" });
        Assert.Equal(HttpStatusCode.OK, commentPatch.StatusCode);
        await AssertOutboxPairAsync(created.Id, "CommentUpdated");

        using var commentDelete = await ownerClient.DeleteAsync($"/api/v1/tasks/{created.Id}/comments/{comment.Id}");
        Assert.Equal(HttpStatusCode.NoContent, commentDelete.StatusCode);
        await AssertOutboxPairAsync(created.Id, "CommentDeleted");

        using var deleteResponse = await ownerClient.DeleteAsync($"/api/v1/tasks/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        await AssertOutboxPairAsync(created.Id, "TaskDeleted");

        using var restoreResponse = await ownerClient.PostAsync($"/api/v1/tasks/{created.Id}/restore", content: null);
        Assert.Equal(HttpStatusCode.OK, restoreResponse.StatusCode);
        await AssertOutboxPairAsync(created.Id, "TaskRestored");
    }

    /// <summary>
    /// Removing a project member writes TaskUpdated and TaskAssigned outbox rows for affected tasks.
    /// </summary>
    [Fact]
    public async Task RemoveMember_WritesTaskUpdatedAndTaskAssignedOutboxRows()
    {
        var adminClient = _factory.CreateClient();
        var ownerClient = _factory.CreateClient();
        var memberClient = _factory.CreateClient();
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));
        var member = await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, memberClient, "Changed12"));

        using var projectResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = $"MemberOutbox-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Created, projectResponse.StatusCode);
        var project = await projectResponse.Content.ReadFromJsonAsync<TaskProjectDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(project);

        using var addMember = await ownerClient.PostAsJsonAsync(
            $"/api/v1/projects/{project.Id}/members",
            new { userId = member.Id, role = "Member" });
        Assert.Equal(HttpStatusCode.Created, addMember.StatusCode);

        using var typesResponse = await ownerClient.GetAsync($"/api/v1/projects/{project.Id}/types");
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskWorkflowTypeDto>>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(types);
        var type = Assert.Single(types);

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks")
        {
            Content = JsonContent.Create(new
            {
                projectId = project.Id,
                typeId = type.Id,
                title = "Assigned to member",
                assigneeId = member.Id,
                watcherIds = new[] { member.Id },
            }),
        };
        createRequest.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        using var createdResponse = await ownerClient.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(created);

        using var removeMember = await ownerClient.DeleteAsync($"/api/v1/projects/{project.Id}/members/{member.Id}");
        Assert.Equal(HttpStatusCode.NoContent, removeMember.StatusCode);

        await AssertOutboxPairAsync(created.Id, "TaskUpdated");
        await AssertOutboxPairAsync(created.Id, "TaskAssigned", minimumCount: 2);
    }

    /// <summary>
    /// Verifies visibility batch validation returns ProblemDetails.
    /// </summary>
    [Fact]
    public async Task VisibilityBatch_RejectsMoreThanOneHundredIds()
    {
        var adminClient = _factory.CreateClient();
        var ownerClient = _factory.CreateClient();
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(_factory.Emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));

        var ids = Enumerable.Range(0, 101).Select(_ => Guid.NewGuid()).ToArray();
        using var response = await ownerClient.PostAsJsonAsync("/api/v1/tasks/visibility", new { taskIds = ids });
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("validation_error", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("taskIds", body, StringComparison.OrdinalIgnoreCase);
    }

    private async Task AssertOutboxPairAsync(Guid taskId, string eventType, int minimumCount = 1)
    {
        await using var connection = new NpgsqlConnection(_factory.ConnectionString);
        await connection.OpenAsync();
        var sync = await CountAsync(connection, "sync_outbox", taskId, eventType);
        var rabbit = await CountAsync(connection, "rabbit_outbox", taskId, eventType);
        Assert.True(sync >= minimumCount, $"Expected SyncOutbox {eventType} for task {taskId}.");
        Assert.Equal(sync, rabbit);

        await using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*) FROM sync_outbox s
            INNER JOIN rabbit_outbox r ON r."EventId" = s."EventId"
            WHERE s."TaskId" = @taskId AND s."EventType" = @eventType
            """;
        command.Parameters.AddWithValue("taskId", taskId);
        command.Parameters.AddWithValue("eventType", eventType);
        var matched = (long)(await command.ExecuteScalarAsync() ?? 0L);
        Assert.Equal(sync, matched);
    }

    private static async Task<long> CountAsync(NpgsqlConnection connection, string table, Guid taskId, string eventType)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = $"""SELECT COUNT(*) FROM {table} WHERE "TaskId" = @taskId AND "EventType" = @eventType""";
        command.Parameters.AddWithValue("taskId", taskId);
        command.Parameters.AddWithValue("eventType", eventType);
        return (long)(await command.ExecuteScalarAsync() ?? 0L);
    }
}

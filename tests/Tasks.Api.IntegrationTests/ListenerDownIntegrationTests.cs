using System.Net;
using System.Net.Http.Json;
using Npgsql;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests for task success while the HTTP listener is down.
/// </summary>
[Collection(ApiWorkersCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ListenerDownIntegrationTests
{
    private readonly TasksApiWorkersWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListenerDownIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">API host with workers enabled.</param>
    public ListenerDownIntegrationTests(TasksApiWorkersWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Verifies create succeeds and the sync outbox stays pending after a delivery attempt.
    /// </summary>
    [Fact]
    public async Task CreateTask_SucceedsWhenListenerIsDown()
    {
        var adminClient = _factory.CreateClient();
        var ownerClient = _factory.CreateClient();
        var tokens = await ApiTestHelpers.LoginAsync(
            adminClient,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);
        ApiTestHelpers.UseBearer(adminClient, tokens.AccessToken);

        var email = $"down-{Guid.NewGuid():N}@example.com";
        using var createUser = await adminClient.PostAsJsonAsync(
            "/api/v1/admin/users",
            new { email, lastName = "Testov", firstName = "Test", canCreateProjects = true });
        Assert.True(createUser.IsSuccessStatusCode, await createUser.Content.ReadAsStringAsync());
        var temporaryPassword = _factory.Emails.GetTemporaryPassword(email);
        var firstLogin = await ApiTestHelpers.LoginAsync(ownerClient, email, temporaryPassword);
        ApiTestHelpers.UseBearer(ownerClient, firstLogin.AccessToken);
        using var change = await ownerClient.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { currentPassword = temporaryPassword, newPassword = "Changed12" });
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        var ready = await ApiTestHelpers.LoginAsync(ownerClient, email, "Changed12");
        ApiTestHelpers.UseBearer(ownerClient, ready.AccessToken);

        using var projectResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = $"Down-{Guid.NewGuid():N}" });
        var project = await projectResponse.Content.ReadFromJsonAsync<TaskProjectDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(project);
        using var typesResponse = await ownerClient.GetAsync($"/api/v1/projects/{project.Id}/types");
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskWorkflowTypeDto>>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(types);
        var type = Assert.Single(types);

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks")
        {
            Content = JsonContent.Create(new { projectId = project.Id, typeId = type.Id, title = "Still created" }),
        };
        createRequest.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        using var createdResponse = await ownerClient.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(created);

        var pending = false;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            await using var connection = new NpgsqlConnection(_factory.ConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT "Status", "AttemptCount" FROM sync_outbox
                WHERE "TaskId" = @taskId AND "EventType" = 'TaskCreated'
                """;
            command.Parameters.AddWithValue("taskId", created.Id);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var status = reader.GetString(0);
                var attempts = reader.GetInt32(1);
                if (status == "Pending" && attempts >= 1)
                {
                    pending = true;
                    break;
                }
            }

            await Task.Delay(500);
        }

        Assert.True(pending, "Expected sync_outbox to stay Pending with AttemptCount >= 1.");
    }
}

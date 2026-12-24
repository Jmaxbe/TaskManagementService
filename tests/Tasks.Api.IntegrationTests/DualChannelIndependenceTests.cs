using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Integration tests that one delivery channel can succeed while the other is down.
/// </summary>
[Trait("Category", "Integration")]
public sealed class DualChannelIndependenceTests
{
    /// <summary>
    /// RabbitMQ delivery succeeds while the HTTP listener is unreachable.
    /// </summary>
    [Fact]
    public async Task CreateTask_RabbitSucceedsWhenHttpListenerIsDown()
    {
        await using var factory = new DualChannelHttpDownWebApplicationFactory();
        await factory.InitializeAsync();
        using var ownerClient = factory.CreateClient();
        var created = await CreateTaskAsync(ownerClient, factory.Emails, factory);
        await WaitForOutboxAsync(factory.ConnectionString, "rabbit_outbox", created.Id, "Processed", requireAttempt: false);
        await WaitForOutboxAsync(factory.ConnectionString, "sync_outbox", created.Id, "Pending", requireAttempt: true);
    }

    /// <summary>
    /// HTTP listener delivery succeeds while RabbitMQ is unreachable.
    /// </summary>
    [Fact]
    public async Task CreateTask_HttpSucceedsWhenRabbitMqIsDown()
    {
        await using var fixture = new DualChannelRabbitDownFixture();
        await fixture.InitializeAsync();
        using var ownerClient = fixture.Api.CreateClient();
        var created = await CreateTaskAsync(ownerClient, fixture.Api.Emails, fixture.Api);
        await WaitForOutboxAsync(fixture.TasksConnectionString, "sync_outbox", created.Id, "Processed", requireAttempt: false);
        await WaitForOutboxAsync(fixture.TasksConnectionString, "rabbit_outbox", created.Id, "Pending", requireAttempt: true);
        await WaitForListenerEventAsync(fixture.HttpListenerConnectionString, created.Id);
    }

    private static async Task<TaskDetailDto> CreateTaskAsync(
        HttpClient ownerClient,
        CapturingEmailSender emails,
        WebApplicationFactory<Program> factory)
    {
        using var adminClient = factory.CreateClient();
        await ApiTestHelpers.CreateReadyUserAsync(
            new CreateReadyUserRequest(emails, adminClient, ownerClient, "Changed12", CanCreateProjects: true));

        using var projectResponse = await ownerClient.PostAsJsonAsync(
            "/api/v1/projects",
            new { name = $"Channel-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Created, projectResponse.StatusCode);
        var project = await projectResponse.Content.ReadFromJsonAsync<TaskProjectDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(project);
        using var typesResponse = await ownerClient.GetAsync($"/api/v1/projects/{project.Id}/types");
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskWorkflowTypeDto>>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(types);
        var type = Assert.Single(types);

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks")
        {
            Content = JsonContent.Create(new { projectId = project.Id, typeId = type.Id, title = "Channel task" }),
        };
        createRequest.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        using var createdResponse = await ownerClient.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(ApiTestHelpers.JsonOptions);
        Assert.NotNull(created);
        return created;
    }

    private static async Task WaitForOutboxAsync(
        string connectionString,
        string table,
        Guid taskId,
        string expectedStatus,
        bool requireAttempt)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText =
                $"""
                SELECT "Status", "AttemptCount" FROM {table}
                WHERE "TaskId" = @taskId AND "EventType" = 'TaskCreated'
                """;
            command.Parameters.AddWithValue("taskId", taskId);
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var status = reader.GetString(0);
                var attempts = reader.GetInt32(1);
                if (status == expectedStatus && (!requireAttempt || attempts >= 1))
                {
                    return;
                }
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException($"Expected {table} TaskCreated to be {expectedStatus}.");
    }

    private static async Task WaitForListenerEventAsync(string connectionString, Guid taskId)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """SELECT COUNT(*) FROM events WHERE "TaskId" = @taskId""";
            command.Parameters.AddWithValue("taskId", taskId);
            var count = (long)(await command.ExecuteScalarAsync() ?? 0L);
            if (count >= 1)
            {
                return;
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException("HTTP listener did not store the created task event.");
    }
}

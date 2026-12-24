using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// End-to-end delivery from Tasks.Api to both listeners.
/// </summary>
[Collection(EventDeliveryEndToEndCollection.Name)]
[Trait("Category", "Integration")]
public sealed class EventDeliveryEndToEndTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly EventDeliveryEndToEndFixture _fixture;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventDeliveryEndToEndTests"/> class.
    /// </summary>
    /// <param name="fixture">Combined hosts.</param>
    public EventDeliveryEndToEndTests(EventDeliveryEndToEndFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// Creates a task and comment, waits for both listeners, and reads events with the user JWT.
    /// </summary>
    [Fact]
    public async Task CreateTaskAndComment_DeliversToBothListeners()
    {
        var api = _fixture.Api.CreateClient();
        var admin = _fixture.Api.CreateClient();
        var outsider = _fixture.Api.CreateClient();
        var owner = await CreateReadyUserAsync(admin, api, canCreateProjects: true);
        var stranger = await CreateReadyUserAsync(admin, outsider, canCreateProjects: false);

        using var projectResponse = await api.PostAsJsonAsync("/api/v1/projects", new { name = $"E2E-{Guid.NewGuid():N}" });
        Assert.Equal(HttpStatusCode.Created, projectResponse.StatusCode);
        var project = await projectResponse.Content.ReadFromJsonAsync<TaskProjectDto>(JsonOptions);
        Assert.NotNull(project);
        using var typesResponse = await api.GetAsync($"/api/v1/projects/{project.Id}/types");
        var types = await typesResponse.Content.ReadFromJsonAsync<List<TaskWorkflowTypeDto>>(JsonOptions);
        Assert.NotNull(types);
        var type = Assert.Single(types);

        using var createRequest = new HttpRequestMessage(HttpMethod.Post, "/api/v1/tasks")
        {
            Content = JsonContent.Create(new { projectId = project.Id, typeId = type.Id, title = "E2E task" }),
        };
        createRequest.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString("N"));
        using var createdResponse = await api.SendAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createdResponse.StatusCode);
        var created = await createdResponse.Content.ReadFromJsonAsync<TaskDetailDto>(JsonOptions);
        Assert.NotNull(created);

        using var commentResponse = await api.PostAsJsonAsync(
            $"/api/v1/tasks/{created.Id}/comments",
            new { body = "E2E comment" });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);

        var createdEventId = await WaitForOutboxEventIdAsync(created.Id, "TaskCreated");
        var commentEventId = await WaitForOutboxEventIdAsync(created.Id, "CommentAdded");

        await WaitForListenerEventAsync(_fixture.HttpListenerConnectionString, createdEventId);
        await WaitForListenerEventAsync(_fixture.HttpListenerConnectionString, commentEventId);
        await WaitForListenerEventAsync(_fixture.ConsumerConnectionString, createdEventId);
        await WaitForListenerEventAsync(_fixture.ConsumerConnectionString, commentEventId);

        await AssertReadableAsync(_fixture.HttpListener.CreateClient(), api, createdEventId, commentEventId);
        await AssertReadableAsync(_fixture.ConsumerListener.CreateClient(), api, createdEventId, commentEventId);

        _ = stranger;
        using var hiddenHttp = _fixture.HttpListener.CreateClient();
        hiddenHttp.DefaultRequestHeaders.Authorization = outsider.DefaultRequestHeaders.Authorization;
        using var hiddenHttpGet = await hiddenHttp.GetAsync($"/api/v1/events/{createdEventId}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenHttpGet.StatusCode);

        using var hiddenConsumer = _fixture.ConsumerListener.CreateClient();
        hiddenConsumer.DefaultRequestHeaders.Authorization = outsider.DefaultRequestHeaders.Authorization;
        using var hiddenConsumerGet = await hiddenConsumer.GetAsync($"/api/v1/events/{createdEventId}");
        Assert.Equal(HttpStatusCode.NotFound, hiddenConsumerGet.StatusCode);

        _ = owner;
    }

    private async Task AssertReadableAsync(HttpClient listener, HttpClient api, Guid createdEventId, Guid commentEventId)
    {
        listener.DefaultRequestHeaders.Authorization = api.DefaultRequestHeaders.Authorization;
        using var listResponse = await listener.GetAsync("/api/v1/events?page=1&pageSize=50");
        var listBody = await listResponse.Content.ReadAsStringAsync();
        Assert.True(listResponse.IsSuccessStatusCode, listBody);
        var list = JsonSerializer.Deserialize<EventListDto>(listBody, JsonOptions);
        Assert.NotNull(list);
        Assert.Contains(list.Items, item => item.EventId == createdEventId);
        Assert.Contains(list.Items, item => item.EventId == commentEventId);

        using var createdGet = await listener.GetAsync($"/api/v1/events/{createdEventId}");
        Assert.Equal(HttpStatusCode.OK, createdGet.StatusCode);
        using var commentGet = await listener.GetAsync($"/api/v1/events/{commentEventId}");
        Assert.Equal(HttpStatusCode.OK, commentGet.StatusCode);
    }

    private async Task<Guid> WaitForOutboxEventIdAsync(Guid taskId, string eventType)
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            await using var connection = new NpgsqlConnection(_fixture.TasksConnectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText =
                """
                SELECT s."EventId" FROM sync_outbox s
                INNER JOIN rabbit_outbox r ON r."EventId" = s."EventId"
                WHERE s."TaskId" = @taskId AND s."EventType" = @eventType
                """;
            command.Parameters.AddWithValue("taskId", taskId);
            command.Parameters.AddWithValue("eventType", eventType);
            var value = await command.ExecuteScalarAsync();
            if (value is Guid eventId)
            {
                return eventId;
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException($"Outbox event {eventType} was not written.");
    }

    private static async Task WaitForListenerEventAsync(string connectionString, Guid eventId)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = """SELECT COUNT(*) FROM events WHERE "Id" = @id""";
            command.Parameters.AddWithValue("id", eventId);
            var count = (long)(await command.ExecuteScalarAsync() ?? 0L);
            if (count == 1)
            {
                return;
            }

            await Task.Delay(500);
        }

        throw new InvalidOperationException($"Listener did not store event {eventId}.");
    }

    private async Task<ReadyUser> CreateReadyUserAsync(HttpClient admin, HttpClient user, bool canCreateProjects)
    {
        var tokens = await ApiTestHelpers.LoginAsync(
            admin,
            TasksApiWebApplicationFactory.AdminEmail,
            TasksApiWebApplicationFactory.AdminPassword);
        ApiTestHelpers.UseBearer(admin, tokens.AccessToken);
        var email = $"e2e-{Guid.NewGuid():N}@example.com";
        using var createResponse = await admin.PostAsJsonAsync(
            "/api/v1/admin/users",
            new { email, lastName = "Testov", firstName = "Test", canCreateProjects });
        Assert.True(createResponse.IsSuccessStatusCode, await createResponse.Content.ReadAsStringAsync());
        var created = JsonSerializer.Deserialize<AdminUserDto>(await createResponse.Content.ReadAsStringAsync(), JsonOptions);
        Assert.NotNull(created);
        var temporaryPassword = _fixture.Emails.GetTemporaryPassword(email);
        var firstLogin = await ApiTestHelpers.LoginAsync(user, email, temporaryPassword);
        ApiTestHelpers.UseBearer(user, firstLogin.AccessToken);
        using var change = await user.PostAsJsonAsync(
            "/api/v1/auth/change-password",
            new { currentPassword = temporaryPassword, newPassword = "Changed12" });
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        var ready = await ApiTestHelpers.LoginAsync(user, email, "Changed12");
        ApiTestHelpers.UseBearer(user, ready.AccessToken);
        return new ReadyUser(created.Id, email, "Changed12", ready);
    }

    private sealed record EventItemDto(Guid EventId);

    private sealed record EventListDto(List<EventItemDto> Items, int Page, int PageSize, int TotalCount);
}

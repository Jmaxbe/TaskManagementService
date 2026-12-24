using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Contracts;

namespace Tasks.Listener.Http.IntegrationTests;

/// <summary>
/// Integration tests for HTTP listener ingest, deduplication, auth, and reads.
/// </summary>
[Trait("Category", "Integration")]
[Collection(HttpListenerCollection.Name)]
public sealed class EventDeliveryIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly HttpListenerWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventDeliveryIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">HTTP listener host.</param>
    public EventDeliveryIntegrationTests(HttpListenerWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Verifies ingest requires a service JWT and persists then deduplicates by event identifier.
    /// </summary>
    [Fact]
    public async Task Ingest_RequiresServiceJwt_PersistsAndDedups()
    {
        using var client = _factory.CreateClient();
        _factory.Visibility.VisibleTaskIds.Clear();
        var envelope = CreateEnvelope();

        using var anonymous = await client.PostAsJsonAsync("/api/v1/events", envelope, JsonSerializerOptionsHelper.Default);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateUserToken(Guid.NewGuid()));
        using var userToken = await client.PostAsJsonAsync("/api/v1/events", envelope, JsonSerializerOptionsHelper.Default);
        Assert.Equal(HttpStatusCode.Unauthorized, userToken.StatusCode);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateServiceToken());
        using var first = await client.PostAsJsonAsync("/api/v1/events", envelope, JsonSerializerOptionsHelper.Default);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        using var second = await client.PostAsJsonAsync("/api/v1/events", envelope, JsonSerializerOptionsHelper.Default);
        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateUserToken(envelope.ActorUserId));
        using var listResponse = await client.GetAsync("/api/v1/events?page=1&pageSize=20");
        var listBody = await listResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = JsonSerializer.Deserialize<EventListDto>(listBody, JsonOptions);
        Assert.NotNull(list);
        Assert.Contains(list.Items, item => item.EventId == envelope.EventId);
        Assert.Equal(1, list.Items.Count(item => item.EventId == envelope.EventId));

        using var getResponse = await client.GetAsync($"/api/v1/events/{envelope.EventId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    /// <summary>
    /// Verifies a user cannot read events of tasks they cannot access.
    /// </summary>
    [Fact]
    public async Task GetEvents_HidesInaccessibleTasks()
    {
        using var client = _factory.CreateClient();
        var envelope = CreateEnvelope();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateServiceToken());
        using var ingest = await client.PostAsJsonAsync("/api/v1/events", envelope, JsonSerializerOptionsHelper.Default);
        Assert.Equal(HttpStatusCode.Accepted, ingest.StatusCode);

        _factory.Visibility.VisibleTaskIds.Clear();
        _factory.Visibility.VisibleTaskIds.Add(Guid.NewGuid());
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateUserToken(Guid.NewGuid()));
        using var hidden = await client.GetAsync($"/api/v1/events/{envelope.EventId}");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        using var listResponse = await client.GetAsync("/api/v1/events?page=1&pageSize=20");
        var list = await listResponse.Content.ReadFromJsonAsync<EventListDto>(JsonOptions);
        Assert.NotNull(list);
        Assert.DoesNotContain(list.Items, item => item.EventId == envelope.EventId);
        _factory.Visibility.VisibleTaskIds.Clear();
    }

    private static TaskEventEnvelope CreateEnvelope()
    {
        using var document = JsonDocument.Parse("""{"title":"HTTP listener"}""");
        return new TaskEventEnvelope(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            EventType.TaskCreated,
            document.RootElement.Clone());
    }

    private sealed record EventItemDto(Guid EventId);

    private sealed record EventListDto(List<EventItemDto> Items, int Page, int PageSize, int TotalCount);
}

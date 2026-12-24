using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BuildingBlocks.Contracts;
using RabbitMQ.Client;

namespace Tasks.Listener.Consumer.IntegrationTests;

/// <summary>
/// Integration tests for RabbitMQ consume, deduplication, and event reads.
/// </summary>
[Trait("Category", "Integration")]
[Collection(ConsumerListenerCollection.Name)]
public sealed class EventDeliveryIntegrationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly ConsumerListenerWebApplicationFactory _factory;

    /// <summary>
    /// Initializes a new instance of the <see cref="EventDeliveryIntegrationTests"/> class.
    /// </summary>
    /// <param name="factory">Consumer listener host.</param>
    public EventDeliveryIntegrationTests(ConsumerListenerWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Verifies the consumer persists an event and ignores a duplicate identifier.
    /// </summary>
    [Fact]
    public async Task Consume_PersistsAndDedups()
    {
        using var client = _factory.CreateClient();
        var envelope = CreateEnvelope();
        Publish(envelope);
        Publish(envelope);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateUserToken(envelope.ActorUserId));

        EventListDto? list = null;
        for (var attempt = 0; attempt < 30; attempt++)
        {
            using var listResponse = await client.GetAsync("/api/v1/events?page=1&pageSize=20");
            var listBody = await listResponse.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            list = JsonSerializer.Deserialize<EventListDto>(listBody, JsonOptions);
            if (list?.Items.Any(item => item.EventId == envelope.EventId) == true)
            {
                break;
            }

            await Task.Delay(500);
        }

        Assert.NotNull(list);
        Assert.Equal(1, list.Items.Count(item => item.EventId == envelope.EventId));
        using var getResponse = await client.GetAsync($"/api/v1/events/{envelope.EventId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    /// <summary>
    /// Verifies event reads require a user JWT and hide inaccessible tasks.
    /// </summary>
    [Fact]
    public async Task GetEvents_RequiresJwtAndHidesInaccessibleTasks()
    {
        using var client = _factory.CreateClient();
        using var anonymous = await client.GetAsync("/api/v1/events");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var envelope = CreateEnvelope();
        Publish(envelope);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateUserToken(envelope.ActorUserId));

        var stored = false;
        for (var attempt = 0; attempt < 30; attempt++)
        {
            using var getResponse = await client.GetAsync($"/api/v1/events/{envelope.EventId}");
            if (getResponse.StatusCode == HttpStatusCode.OK)
            {
                stored = true;
                break;
            }

            await Task.Delay(500);
        }

        Assert.True(stored);
        _factory.Visibility.VisibleTaskIds.Clear();
        _factory.Visibility.VisibleTaskIds.Add(Guid.NewGuid());
        using var hidden = await client.GetAsync($"/api/v1/events/{envelope.EventId}");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        using var listResponse = await client.GetAsync("/api/v1/events?page=1&pageSize=20");
        var list = await listResponse.Content.ReadFromJsonAsync<EventListDto>(JsonOptions);
        Assert.NotNull(list);
        Assert.DoesNotContain(list.Items, item => item.EventId == envelope.EventId);
        _factory.Visibility.VisibleTaskIds.Clear();
    }

    /// <summary>
    /// Invalid JSON, empty envelopes, and unsupported contract versions are dropped without requeue.
    /// </summary>
    [Fact]
    public async Task Consume_PoisonMessages_AreDroppedWithoutRequeue()
    {
        using var client = _factory.CreateClient();
        PublishRaw("{not-json");
        PublishRaw("{}");
        var unsupported = CreateEnvelope() with { ContractVersion = 99 };
        Publish(unsupported);

        await WaitForEmptyQueueAsync();

        var valid = CreateEnvelope();
        Publish(valid);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", JwtTestTokens.CreateUserToken(valid.ActorUserId));

        var stored = false;
        for (var attempt = 0; attempt < 30; attempt++)
        {
            using var getResponse = await client.GetAsync($"/api/v1/events/{valid.EventId}");
            if (getResponse.StatusCode == HttpStatusCode.OK)
            {
                stored = true;
                break;
            }

            await Task.Delay(500);
        }

        Assert.True(stored);
        using var poisonGet = await client.GetAsync($"/api/v1/events/{unsupported.EventId}");
        Assert.Equal(HttpStatusCode.NotFound, poisonGet.StatusCode);
        await WaitForEmptyQueueAsync();
    }

    private void Publish(TaskEventEnvelope envelope)
    {
        var factory = new ConnectionFactory
        {
            HostName = _factory.RabbitHost,
            Port = _factory.RabbitPort,
            UserName = _factory.RabbitUserName,
            Password = _factory.RabbitPassword,
        };
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();
        channel.ExchangeDeclare("task.events", ExchangeType.Topic, durable: true, autoDelete: false);
        channel.QueueDeclare("listener.consumer.events", durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind("listener.consumer.events", "task.events", "task.event");
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(envelope, JsonSerializerOptionsHelper.Default));
        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        channel.BasicPublish("task.events", "task.event", properties, body);
    }

    private void PublishRaw(string payload)
    {
        var factory = new ConnectionFactory
        {
            HostName = _factory.RabbitHost,
            Port = _factory.RabbitPort,
            UserName = _factory.RabbitUserName,
            Password = _factory.RabbitPassword,
        };
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();
        channel.ExchangeDeclare("task.events", ExchangeType.Topic, durable: true, autoDelete: false);
        channel.QueueDeclare("listener.consumer.events", durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind("listener.consumer.events", "task.events", "task.event");
        var properties = channel.CreateBasicProperties();
        properties.Persistent = true;
        channel.BasicPublish("task.events", "task.event", properties, Encoding.UTF8.GetBytes(payload));
    }

    private async Task WaitForEmptyQueueAsync()
    {
        for (var attempt = 0; attempt < 30; attempt++)
        {
            if (QueueMessageCount() == 0)
            {
                return;
            }

            await Task.Delay(500);
        }

        Assert.Equal(0u, QueueMessageCount());
    }

    private uint QueueMessageCount()
    {
        var factory = new ConnectionFactory
        {
            HostName = _factory.RabbitHost,
            Port = _factory.RabbitPort,
            UserName = _factory.RabbitUserName,
            Password = _factory.RabbitPassword,
        };
        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();
        return channel.QueueDeclarePassive("listener.consumer.events").MessageCount;
    }

    private static TaskEventEnvelope CreateEnvelope()
    {
        using var document = JsonDocument.Parse("""{"title":"Consumer listener"}""");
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

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tasks.Listener.Consumer.Application.Abstractions;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Tasks.Listener.Consumer.IntegrationTests;

/// <summary>
/// Hosts Tasks.Listener.Consumer against Testcontainers PostgreSQL and RabbitMQ.
/// </summary>
public sealed class ConsumerListenerWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>
    /// Shared JWT signing key used by tests.
    /// </summary>
    public const string SigningKey = "integration-test-signing-key-32b!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("listener_consumer")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly RabbitMqContainer _rabbit = new RabbitMqBuilder()
        .WithImage("rabbitmq:3-management")
        .WithUsername("guest")
        .WithPassword("guest")
        .Build();

    /// <summary>
    /// Gets the stub visibility client.
    /// </summary>
    public StubTaskVisibilityClient Visibility { get; } = new();

    /// <summary>
    /// Gets the RabbitMQ connection string host.
    /// </summary>
    public string RabbitHost => _rabbit.Hostname;

    /// <summary>
    /// Gets the mapped RabbitMQ port.
    /// </summary>
    public int RabbitPort => _rabbit.GetMappedPublicPort(5672);

    /// <summary>
    /// Gets the RabbitMQ user name.
    /// </summary>
    public string RabbitUserName => "guest";

    /// <summary>
    /// Gets the RabbitMQ password.
    /// </summary>
    public string RabbitPassword => "guest";

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await _postgres.StartAsync().ConfigureAwait(false);
        await _rabbit.StartAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public new async Task DisposeAsync()
    {
        await base.DisposeAsync().ConfigureAwait(false);
        await _rabbit.DisposeAsync().ConfigureAwait(false);
        await _postgres.DisposeAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:ListenerConsumer", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Jwt:Issuer", "Tasks.Api");
        builder.UseSetting("Jwt:UserAudience", "Tasks.Api");
        builder.UseSetting("TasksApi:BaseUrl", "http://127.0.0.1:9");
        builder.UseSetting("RabbitMq:Host", _rabbit.Hostname);
        builder.UseSetting("RabbitMq:Port", _rabbit.GetMappedPublicPort(5672).ToString());
        builder.UseSetting("RabbitMq:UserName", RabbitUserName);
        builder.UseSetting("RabbitMq:Password", RabbitPassword);
        builder.UseSetting("RabbitMq:ConsumerEnabled", "true");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITaskVisibilityClient>();
            services.AddSingleton<ITaskVisibilityClient>(Visibility);
        });
    }
}

/// <summary>
/// Shared consumer listener host collection.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ConsumerListenerCollection : ICollectionFixture<ConsumerListenerWebApplicationFactory>
{
    /// <summary>
    /// Collection name.
    /// </summary>
    public const string Name = "ConsumerListener";
}

/// <summary>
/// Test stub that allows configured task identifiers.
/// </summary>
public sealed class StubTaskVisibilityClient : ITaskVisibilityClient
{
    /// <summary>
    /// Gets the task identifiers treated as visible. Empty means all tasks are visible.
    /// </summary>
    public HashSet<Guid> VisibleTaskIds { get; } = [];

    /// <inheritdoc />
    public Task<bool> CanAccessAsync(Guid taskId, CancellationToken cancellationToken)
    {
        _ = cancellationToken;
        return Task.FromResult(VisibleTaskIds.Count == 0 || VisibleTaskIds.Contains(taskId));
    }

    /// <inheritdoc />
    public Task<IReadOnlySet<Guid>> FilterVisibleAsync(IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(taskIds);
        _ = cancellationToken;
        IReadOnlySet<Guid> visible = VisibleTaskIds.Count == 0
            ? taskIds.ToHashSet()
            : taskIds.Where(VisibleTaskIds.Contains).ToHashSet();
        return Task.FromResult(visible);
    }
}

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tasks.Listener.Http.Application.Abstractions;
using Testcontainers.PostgreSql;

namespace Tasks.Listener.Http.IntegrationTests;

/// <summary>
/// Hosts Tasks.Listener.Http against Testcontainers PostgreSQL.
/// </summary>
public sealed class HttpListenerWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>
    /// Shared JWT signing key used by tests.
    /// </summary>
    public const string SigningKey = "integration-test-signing-key-32b!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("listener_http")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    /// <summary>
    /// Gets the stub visibility client.
    /// </summary>
    public StubTaskVisibilityClient Visibility { get; } = new();

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await _postgres.StartAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public new async Task DisposeAsync()
    {
        await base.DisposeAsync().ConfigureAwait(false);
        await _postgres.DisposeAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:ListenerHttp", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("Jwt:Issuer", "Tasks.Api");
        builder.UseSetting("Jwt:UserAudience", "Tasks.Api");
        builder.UseSetting("Jwt:ServiceAudience", "tasks-listener");
        builder.UseSetting("TasksApi:BaseUrl", "http://127.0.0.1:9");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ITaskVisibilityClient>();
            services.AddSingleton<ITaskVisibilityClient>(Visibility);
        });
    }
}

/// <summary>
/// Shared HTTP listener host collection.
/// </summary>
[CollectionDefinition(Name)]
public sealed class HttpListenerCollection : ICollectionFixture<HttpListenerWebApplicationFactory>
{
    /// <summary>
    /// Collection name.
    /// </summary>
    public const string Name = "HttpListener";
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

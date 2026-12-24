extern alias ListenerHttpHost;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Infrastructure.Events;
using Testcontainers.PostgreSql;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Hosts Tasks.Api with workers enabled, the HTTP listener reachable, and RabbitMQ unreachable.
/// </summary>
public sealed class DualChannelRabbitDownFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("tasks")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly string _avatarRoot = Path.Combine(Path.GetTempPath(), "tasks-rabbit-down-" + Guid.NewGuid().ToString("N"));
    private readonly MutableHandler _listenerHandler = new();
    private readonly MutableHandler _apiHandler = new();

    /// <summary>
    /// Gets the Tasks.Api factory.
    /// </summary>
    public DualChannelApiFactory Api { get; private set; } = null!;

    /// <summary>
    /// Gets the HTTP listener factory.
    /// </summary>
    public DualChannelHttpListenerFactory HttpListener { get; private set; } = null!;

    /// <summary>
    /// Gets the Tasks.Api database connection string.
    /// </summary>
    public string TasksConnectionString { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the HTTP listener database connection string.
    /// </summary>
    public string HttpListenerConnectionString { get; private set; } = string.Empty;

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await _postgres.StartAsync().ConfigureAwait(false);
        await CreateListenerDatabaseAsync().ConfigureAwait(false);
        TasksConnectionString = _postgres.GetConnectionString();
        HttpListenerConnectionString = ReplaceDatabase(TasksConnectionString, "listener_http");
        Api = new DualChannelApiFactory(TasksConnectionString, _avatarRoot, _listenerHandler);
        HttpListener = new DualChannelHttpListenerFactory(HttpListenerConnectionString, _apiHandler);
        _ = Api.Services;
        _ = HttpListener.Services;
        _listenerHandler.Inner = HttpListener.Server.CreateHandler();
        _apiHandler.Inner = Api.Server.CreateHandler();
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        if (HttpListener is not null)
        {
            await HttpListener.DisposeAsync().ConfigureAwait(false);
        }

        if (Api is not null)
        {
            await Api.DisposeAsync().ConfigureAwait(false);
        }

        await _postgres.DisposeAsync().ConfigureAwait(false);
        if (Directory.Exists(_avatarRoot))
        {
            Directory.Delete(_avatarRoot, recursive: true);
        }
    }

    private async Task CreateListenerDatabaseAsync()
    {
        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "CREATE DATABASE listener_http";
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private static string ReplaceDatabase(string connectionString, string database)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = database,
        };
        return builder.ConnectionString;
    }
}

/// <summary>
/// Tasks.Api host used when RabbitMQ is down.
/// </summary>
public sealed class DualChannelApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly string _avatarRoot;
    private readonly MutableHandler _listenerHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="DualChannelApiFactory"/> class.
    /// </summary>
    /// <param name="connectionString">Tasks database connection string.</param>
    /// <param name="avatarRoot">Local avatar directory.</param>
    /// <param name="listenerHandler">Handler that forwards ingest calls to the HTTP listener.</param>
    public DualChannelApiFactory(string connectionString, string avatarRoot, MutableHandler listenerHandler)
    {
        _connectionString = connectionString;
        _avatarRoot = avatarRoot;
        _listenerHandler = listenerHandler;
    }

    /// <summary>
    /// Gets the capturing email sender.
    /// </summary>
    public CapturingEmailSender Emails { get; } = new();

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Tasks", _connectionString);
        builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-32b!");
        builder.UseSetting("SystemAdmin:Email", TasksApiWebApplicationFactory.AdminEmail);
        builder.UseSetting("SystemAdmin:Password", TasksApiWebApplicationFactory.AdminPassword);
        builder.UseSetting("SystemAdmin:LastName", "Admin");
        builder.UseSetting("SystemAdmin:FirstName", "System");
        builder.UseSetting("AvatarStorage:Provider", "Local");
        builder.UseSetting("AvatarStorage:Local:RootPath", _avatarRoot);
        builder.UseSetting("EventDelivery:WorkersEnabled", "true");
        builder.UseSetting("EventDelivery:PollIntervalSeconds", "1");
        builder.UseSetting("EventDelivery:HttpListenerBaseUrl", "http://listener.test");
        builder.UseSetting("RabbitMq:Host", "127.0.0.1");
        builder.UseSetting("RabbitMq:Port", "1");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
            services.AddHttpClient(HttpListenerClient.HttpClientName)
                .ConfigurePrimaryHttpMessageHandler(() => _listenerHandler);
        });
    }
}

/// <summary>
/// HTTP listener host used when RabbitMQ is down.
/// </summary>
public sealed class DualChannelHttpListenerFactory : WebApplicationFactory<ListenerHttpHost::Program>
{
    private readonly string _connectionString;
    private readonly MutableHandler _apiHandler;

    /// <summary>
    /// Initializes a new instance of the <see cref="DualChannelHttpListenerFactory"/> class.
    /// </summary>
    /// <param name="connectionString">Listener database connection string.</param>
    /// <param name="apiHandler">Handler that forwards visibility calls to Tasks.Api.</param>
    public DualChannelHttpListenerFactory(string connectionString, MutableHandler apiHandler)
    {
        _connectionString = connectionString;
        _apiHandler = apiHandler;
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:ListenerHttp", _connectionString);
        builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-32b!");
        builder.UseSetting("TasksApi:BaseUrl", "http://tasks.test");
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient("TasksApi")
                .ConfigurePrimaryHttpMessageHandler(() => _apiHandler);
        });
    }
}

extern alias ListenerHttpHost;
extern alias ListenerConsumerHost;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Infrastructure.Events;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Hosts Tasks.Api, both listeners, PostgreSQL with three databases, and RabbitMQ.
/// </summary>
public sealed class EventDeliveryEndToEndFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("tasks")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly RabbitMqContainer _rabbit = new RabbitMqBuilder()
        .WithImage("rabbitmq:3-management")
        .WithUsername("guest")
        .WithPassword("guest")
        .Build();

    private readonly string _avatarRoot = Path.Combine(Path.GetTempPath(), "tasks-e2e-" + Guid.NewGuid().ToString("N"));
    private readonly MutableHandler _listenerHandler = new();
    private readonly MutableHandler _apiHandlerForHttp = new();
    private readonly MutableHandler _apiHandlerForConsumer = new();

    /// <summary>
    /// Gets the capturing email sender.
    /// </summary>
    public CapturingEmailSender Emails { get; } = new();

    /// <summary>
    /// Gets the Tasks.Api factory.
    /// </summary>
    public ApiHostFactory Api { get; private set; } = null!;

    /// <summary>
    /// Gets the HTTP listener factory.
    /// </summary>
    public HttpListenerHostFactory HttpListener { get; private set; } = null!;

    /// <summary>
    /// Gets the consumer listener factory.
    /// </summary>
    public ConsumerListenerHostFactory ConsumerListener { get; private set; } = null!;

    /// <summary>
    /// Gets the Tasks.Api database connection string.
    /// </summary>
    public string TasksConnectionString { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the HTTP listener database connection string.
    /// </summary>
    public string HttpListenerConnectionString { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the consumer listener database connection string.
    /// </summary>
    public string ConsumerConnectionString { get; private set; } = string.Empty;

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await _postgres.StartAsync().ConfigureAwait(false);
        await _rabbit.StartAsync().ConfigureAwait(false);
        await CreateListenerDatabasesAsync().ConfigureAwait(false);

        var tasksConnection = _postgres.GetConnectionString();
        TasksConnectionString = tasksConnection;
        HttpListenerConnectionString = ReplaceDatabase(tasksConnection, "listener_http");
        ConsumerConnectionString = ReplaceDatabase(tasksConnection, "listener_consumer");

        Api = new ApiHostFactory(tasksConnection, _rabbit, _avatarRoot, Emails, _listenerHandler);
        HttpListener = new HttpListenerHostFactory(HttpListenerConnectionString, _apiHandlerForHttp);
        ConsumerListener = new ConsumerListenerHostFactory(ConsumerConnectionString, _rabbit, _apiHandlerForConsumer);

        _ = Api.Services;
        _ = HttpListener.Services;
        _ = ConsumerListener.Services;
        _listenerHandler.Inner = HttpListener.Server.CreateHandler();
        _apiHandlerForHttp.Inner = Api.Server.CreateHandler();
        _apiHandlerForConsumer.Inner = Api.Server.CreateHandler();
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        if (ConsumerListener is not null)
        {
            await ConsumerListener.DisposeAsync().ConfigureAwait(false);
        }

        if (HttpListener is not null)
        {
            await HttpListener.DisposeAsync().ConfigureAwait(false);
        }

        if (Api is not null)
        {
            await Api.DisposeAsync().ConfigureAwait(false);
        }

        await _rabbit.DisposeAsync().ConfigureAwait(false);
        await _postgres.DisposeAsync().ConfigureAwait(false);
        if (Directory.Exists(_avatarRoot))
        {
            Directory.Delete(_avatarRoot, recursive: true);
        }
    }

    private async Task CreateListenerDatabasesAsync()
    {
        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync().ConfigureAwait(false);
        await using (var http = connection.CreateCommand())
        {
            http.CommandText = "CREATE DATABASE listener_http";
            await http.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        await using var consumer = connection.CreateCommand();
        consumer.CommandText = "CREATE DATABASE listener_consumer";
        await consumer.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private static string ReplaceDatabase(string connectionString, string database)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = database,
        };
        return builder.ConnectionString;
    }

    /// <summary>
    /// Tasks.Api host for end-to-end delivery.
    /// </summary>
    public sealed class ApiHostFactory : WebApplicationFactory<Program>
    {
        private readonly string _connectionString;
        private readonly RabbitMqContainer _rabbit;
        private readonly string _avatarRoot;
        private readonly CapturingEmailSender _emails;
        private readonly MutableHandler _listenerHandler;

        /// <summary>
        /// Initializes a new instance of the <see cref="ApiHostFactory"/> class.
        /// </summary>
        public ApiHostFactory(
            string connectionString,
            RabbitMqContainer rabbit,
            string avatarRoot,
            CapturingEmailSender emails,
            MutableHandler listenerHandler)
        {
            _connectionString = connectionString;
            _rabbit = rabbit;
            _avatarRoot = avatarRoot;
            _emails = emails;
            _listenerHandler = listenerHandler;
        }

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
            builder.UseSetting("RabbitMq:Host", _rabbit.Hostname);
            builder.UseSetting("RabbitMq:Port", _rabbit.GetMappedPublicPort(5672).ToString());
            builder.UseSetting("RabbitMq:UserName", "guest");
            builder.UseSetting("RabbitMq:Password", "guest");
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IEmailSender>();
                services.AddSingleton<IEmailSender>(_emails);
                services.AddHttpClient(HttpListenerClient.HttpClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => _listenerHandler);
            });
        }
    }

    /// <summary>
    /// HTTP listener host for end-to-end delivery.
    /// </summary>
    public sealed class HttpListenerHostFactory : WebApplicationFactory<ListenerHttpHost::Program>
    {
        private readonly string _connectionString;
        private readonly MutableHandler _apiHandler;

        /// <summary>
        /// Initializes a new instance of the <see cref="HttpListenerHostFactory"/> class.
        /// </summary>
        public HttpListenerHostFactory(string connectionString, MutableHandler apiHandler)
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

    /// <summary>
    /// Consumer listener host for end-to-end delivery.
    /// </summary>
    public sealed class ConsumerListenerHostFactory : WebApplicationFactory<ListenerConsumerHost::Program>
    {
        private readonly string _connectionString;
        private readonly RabbitMqContainer _rabbit;
        private readonly MutableHandler _apiHandler;

        /// <summary>
        /// Initializes a new instance of the <see cref="ConsumerListenerHostFactory"/> class.
        /// </summary>
        public ConsumerListenerHostFactory(string connectionString, RabbitMqContainer rabbit, MutableHandler apiHandler)
        {
            _connectionString = connectionString;
            _rabbit = rabbit;
            _apiHandler = apiHandler;
        }

        /// <inheritdoc />
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:ListenerConsumer", _connectionString);
            builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-32b!");
            builder.UseSetting("TasksApi:BaseUrl", "http://tasks.test");
            builder.UseSetting("RabbitMq:Host", _rabbit.Hostname);
            builder.UseSetting("RabbitMq:Port", _rabbit.GetMappedPublicPort(5672).ToString());
            builder.UseSetting("RabbitMq:UserName", "guest");
            builder.UseSetting("RabbitMq:Password", "guest");
            builder.UseSetting("RabbitMq:ConsumerEnabled", "true");
            builder.ConfigureTestServices(services =>
            {
                services.AddHttpClient("TasksApi")
                    .ConfigurePrimaryHttpMessageHandler(() => _apiHandler);
            });
        }
    }
}

/// <summary>
/// HTTP handler whose inner target can be assigned after hosts start.
/// </summary>
public sealed class MutableHandler : HttpMessageHandler
{
    /// <summary>
    /// Gets or sets the inner handler.
    /// </summary>
    public HttpMessageHandler? Inner { get; set; }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (Inner is null)
        {
            throw new InvalidOperationException("The target handler is not configured.");
        }

        return new HttpMessageInvoker(Inner, disposeHandler: false).SendAsync(request, cancellationToken);
    }
}

/// <summary>
/// End-to-end delivery collection.
/// </summary>
[CollectionDefinition(Name)]
public sealed class EventDeliveryEndToEndCollection : ICollectionFixture<EventDeliveryEndToEndFixture>
{
    /// <summary>
    /// Collection name.
    /// </summary>
    public const string Name = "EventDeliveryEndToEnd";
}

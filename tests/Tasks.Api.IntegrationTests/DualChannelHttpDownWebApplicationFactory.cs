using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tasks.Api.Application.Abstractions;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Hosts Tasks.Api with workers enabled, RabbitMQ available, and the HTTP listener unreachable.
/// </summary>
public sealed class DualChannelHttpDownWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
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

    private readonly string _avatarRoot = Path.Combine(Path.GetTempPath(), "tasks-http-down-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Gets the capturing email sender.
    /// </summary>
    public CapturingEmailSender Emails { get; } = new();

    /// <summary>
    /// Gets the PostgreSQL connection string.
    /// </summary>
    public string ConnectionString => _postgres.GetConnectionString();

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
        if (Directory.Exists(_avatarRoot))
        {
            Directory.Delete(_avatarRoot, recursive: true);
        }
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Tasks", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", "integration-test-signing-key-32b!");
        builder.UseSetting("SystemAdmin:Email", TasksApiWebApplicationFactory.AdminEmail);
        builder.UseSetting("SystemAdmin:Password", TasksApiWebApplicationFactory.AdminPassword);
        builder.UseSetting("SystemAdmin:LastName", "Admin");
        builder.UseSetting("SystemAdmin:FirstName", "System");
        builder.UseSetting("AvatarStorage:Provider", "Local");
        builder.UseSetting("AvatarStorage:Local:RootPath", _avatarRoot);
        builder.UseSetting("EventDelivery:WorkersEnabled", "true");
        builder.UseSetting("EventDelivery:PollIntervalSeconds", "1");
        builder.UseSetting("EventDelivery:HttpListenerBaseUrl", "http://127.0.0.1:9");
        builder.UseSetting("EventDelivery:HttpTimeoutSeconds", "2");
        builder.UseSetting("RabbitMq:Host", _rabbit.Hostname);
        builder.UseSetting("RabbitMq:Port", _rabbit.GetMappedPublicPort(5672).ToString());
        builder.UseSetting("RabbitMq:UserName", "guest");
        builder.UseSetting("RabbitMq:Password", "guest");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }
}

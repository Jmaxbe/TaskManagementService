using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tasks.Api.Application.Abstractions;
using Testcontainers.PostgreSql;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Hosts Tasks.Api against a Testcontainers PostgreSQL database.
/// </summary>
public sealed class TasksApiWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>
    /// Seeded system administrator email.
    /// </summary>
    public const string AdminEmail = "admin@taskmanagement.local";

    /// <summary>
    /// Seeded system administrator password.
    /// </summary>
    public const string AdminPassword = "Admin1234";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("tasks")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly string _avatarRoot = Path.Combine(Path.GetTempPath(), "tasks-api-avatars-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Gets the capturing email sender.
    /// </summary>
    public CapturingEmailSender Emails { get; } = new();

    /// <summary>
    /// Gets the PostgreSQL connection string for the tasks database.
    /// </summary>
    public string ConnectionString => _postgres.GetConnectionString();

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
        builder.UseSetting("SystemAdmin:Email", AdminEmail);
        builder.UseSetting("SystemAdmin:Password", AdminPassword);
        builder.UseSetting("SystemAdmin:LastName", "Admin");
        builder.UseSetting("SystemAdmin:FirstName", "System");
        builder.UseSetting("AvatarStorage:Provider", "Local");
        builder.UseSetting("AvatarStorage:Local:RootPath", _avatarRoot);
        builder.UseSetting("EventDelivery:WorkersEnabled", "false");
        builder.UseSetting("EventDelivery:HttpListenerBaseUrl", "http://127.0.0.1:9");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IEmailSender>();
            services.AddSingleton<IEmailSender>(Emails);
        });
    }
}

/// <summary>
/// Shared API host collection.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<TasksApiWebApplicationFactory>
{
    /// <summary>
    /// Collection name.
    /// </summary>
    public const string Name = "TasksApi";
}

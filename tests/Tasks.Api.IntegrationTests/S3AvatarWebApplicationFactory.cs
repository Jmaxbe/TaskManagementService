using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tasks.Api.Application.Abstractions;
using Testcontainers.Minio;
using Testcontainers.PostgreSql;

namespace Tasks.Api.IntegrationTests;

/// <summary>
/// Hosts Tasks.Api against PostgreSQL and MinIO with the S3 avatar provider.
/// </summary>
public sealed class S3AvatarWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .WithDatabase("tasks")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly MinioContainer _minio = new MinioBuilder()
        .WithImage("cgr.dev/chainguard/minio:latest")
        .WithUsername("minio")
        .WithPassword("minio123")
        .Build();

    /// <summary>
    /// Gets the capturing email sender.
    /// </summary>
    public CapturingEmailSender Emails { get; } = new();

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await _postgres.StartAsync().ConfigureAwait(false);
        await _minio.StartAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public new async Task DisposeAsync()
    {
        await base.DisposeAsync().ConfigureAwait(false);
        await _minio.DisposeAsync().ConfigureAwait(false);
        await _postgres.DisposeAsync().ConfigureAwait(false);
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
        builder.UseSetting("AvatarStorage:Provider", "S3");
        builder.UseSetting("AvatarStorage:S3:Endpoint", _minio.GetConnectionString());
        builder.UseSetting("AvatarStorage:S3:Bucket", "avatars");
        builder.UseSetting("AvatarStorage:S3:AccessKey", "minio");
        builder.UseSetting("AvatarStorage:S3:SecretKey", "minio123");
        builder.UseSetting("AvatarStorage:S3:ForcePathStyle", "true");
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
/// Shared S3 avatar host collection.
/// </summary>
[CollectionDefinition(Name)]
public sealed class S3AvatarCollection : ICollectionFixture<S3AvatarWebApplicationFactory>
{
    /// <summary>
    /// Collection name.
    /// </summary>
    public const string Name = "TasksApiS3Avatars";
}

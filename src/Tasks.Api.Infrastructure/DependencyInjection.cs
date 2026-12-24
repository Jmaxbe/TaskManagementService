using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Application.Avatars;
using Tasks.Api.Application.Users;
using Tasks.Api.Infrastructure.Avatars;
using Tasks.Api.Infrastructure.Events;
using Tasks.Api.Infrastructure.Identity;
using Tasks.Api.Infrastructure.Mail;
using Tasks.Api.Infrastructure.Persistence;
using Tasks.Api.Infrastructure.Seeding;
using Tasks.Api.Infrastructure.Time;

namespace Tasks.Api.Infrastructure;

/// <summary>
/// Registers Tasks API infrastructure services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds infrastructure-layer services for the Tasks API.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/>.</param>
    /// <param name="configuration"><see cref="IConfiguration"/>.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Tasks")
            ?? throw new InvalidOperationException("ConnectionStrings:Tasks is required.");

        services.AddDbContext<TasksDbContext>(options => options.UseNpgsql(connectionString));
        services.AddHealthChecks()
            .AddDbContextCheck<TasksDbContext>("database");
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<SmtpOptions>(configuration.GetSection(SmtpOptions.SectionName));
        services.Configure<AvatarStorageOptions>(configuration.GetSection(AvatarStorageOptions.SectionName));
        var avatarMaxBytes = configuration.GetValue("AvatarStorage:MaxBytes", AvatarUploadOptions.DefaultMaxBytes);
        services.AddSingleton(new AvatarUploadOptions { MaxBytes = Math.Max(1, avatarMaxBytes) });
        services.Configure<SystemAdminOptions>(configuration.GetSection(SystemAdminOptions.SectionName));
        services.Configure<DemoSeedOptions>(configuration.GetSection(DemoSeedOptions.SectionName));
        services.Configure<InviteEmailOptions>(configuration.GetSection(InviteEmailOptions.SectionName));
        services.Configure<EventDeliveryOptions>(configuration.GetSection(EventDeliveryOptions.SectionName));
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.AddSingleton(sp => sp.GetRequiredService<IOptions<InviteEmailOptions>>().Value);

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<ITaskTypeRepository, TaskTypeRepository>();
        services.AddScoped<ITaskExistenceChecker, TaskExistenceChecker>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<IIdempotencyKeyRepository, IdempotencyKeyRepository>();
        services.AddScoped<ITaskDomainEventSink, OutboxTaskDomainEventSink>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
        services.AddSingleton<ITokenHasher, Sha256TokenHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IIdenticonGenerator, IdenticonGenerator>();
        services.AddSingleton<IAvatarUrlBuilder, RelativeAvatarUrlBuilder>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddScoped<DemoDataSeeder>();
        services.AddScoped<DatabaseInitializer>();

        services.AddSingleton<ServiceTokenIssuer>();
        services.AddSingleton<RabbitMqPublisher>();
        services.AddSingleton<HttpListenerClient>();
        services.AddScoped<SyncOutboxProcessor>();
        services.AddScoped<RabbitOutboxProcessor>();
        AddHttpListenerClient(services, configuration);

        var delivery = configuration.GetSection(EventDeliveryOptions.SectionName).Get<EventDeliveryOptions>()
            ?? new EventDeliveryOptions();
        if (delivery.WorkersEnabled)
        {
            services.AddHostedService<SyncOutboxWorker>();
            services.AddHostedService<RabbitOutboxWorker>();
        }

        var provider = configuration.GetSection(AvatarStorageOptions.SectionName)["Provider"] ?? "Local";
        if (string.Equals(provider, "S3", StringComparison.OrdinalIgnoreCase))
        {
            services.AddSingleton<IAvatarStorage, S3AvatarStorage>();
        }
        else
        {
            services.AddSingleton<IAvatarStorage, LocalAvatarStorage>();
        }

        return services;
    }

    private static void AddHttpListenerClient(IServiceCollection services, IConfiguration configuration)
    {
        var delivery = configuration.GetSection(EventDeliveryOptions.SectionName).Get<EventDeliveryOptions>()
            ?? new EventDeliveryOptions();
        var failures = Math.Max(1, delivery.CircuitBreakerFailures);
        var breakSeconds = Math.Max(1, delivery.CircuitBreakerBreakSeconds);
        var timeoutSeconds = Math.Max(1, delivery.HttpTimeoutSeconds);

        services.AddHttpClient(HttpListenerClient.HttpClientName, client =>
            {
                client.BaseAddress = new Uri(delivery.HttpListenerBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
            })
            .AddPolicyHandler(HttpListenerCircuitPolicy.Create(failures, TimeSpan.FromSeconds(breakSeconds)));
    }
}

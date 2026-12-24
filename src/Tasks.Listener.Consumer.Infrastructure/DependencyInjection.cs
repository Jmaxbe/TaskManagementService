using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tasks.Listener.Consumer.Application.Abstractions;
using Tasks.Listener.Consumer.Infrastructure.Identity;
using Tasks.Listener.Consumer.Infrastructure.Messaging;
using Tasks.Listener.Consumer.Infrastructure.Persistence;
using Tasks.Listener.Consumer.Infrastructure.Seeding;
using Tasks.Listener.Consumer.Infrastructure.Time;
using Tasks.Listener.Consumer.Infrastructure.Visibility;

namespace Tasks.Listener.Consumer.Infrastructure;

/// <summary>
/// Registers consumer listener infrastructure services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds infrastructure-layer services for the consumer listener.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/>.</param>
    /// <param name="configuration"><see cref="IConfiguration"/>.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("ListenerConsumer")
            ?? throw new InvalidOperationException("ConnectionStrings:ListenerConsumer is required.");

        services.AddDbContext<ListenerConsumerDbContext>(options => options.UseNpgsql(connectionString));
        services.AddHealthChecks()
            .AddDbContextCheck<ListenerConsumerDbContext>("database");
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<TasksApiOptions>(configuration.GetSection(TasksApiOptions.SectionName));
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));
        services.AddScoped<IStoredEventRepository, StoredEventRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ITaskVisibilityClient, TasksApiVisibilityClient>();
        services.AddScoped<DatabaseInitializer>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddHttpContextAccessor();

        var tasksApi = configuration.GetSection(TasksApiOptions.SectionName).Get<TasksApiOptions>() ?? new TasksApiOptions();
        services.AddHttpClient(TasksApiVisibilityClient.HttpClientName, client =>
        {
            client.BaseAddress = new Uri(tasksApi.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(Math.Max(1, tasksApi.TimeoutSeconds));
        });

        var consumerEnabled = configuration.GetValue("RabbitMq:ConsumerEnabled", true);
        if (consumerEnabled)
        {
            services.AddHostedService<RabbitMqConsumerWorker>();
        }

        return services;
    }
}

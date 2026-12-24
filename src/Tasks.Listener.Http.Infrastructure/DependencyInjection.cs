using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Tasks.Listener.Http.Application.Abstractions;
using Tasks.Listener.Http.Infrastructure.Identity;
using Tasks.Listener.Http.Infrastructure.Persistence;
using Tasks.Listener.Http.Infrastructure.Seeding;
using Tasks.Listener.Http.Infrastructure.Time;
using Tasks.Listener.Http.Infrastructure.Visibility;

namespace Tasks.Listener.Http.Infrastructure;

/// <summary>
/// Registers HTTP listener infrastructure services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds infrastructure-layer services for the HTTP listener.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/>.</param>
    /// <param name="configuration"><see cref="IConfiguration"/>.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("ListenerHttp")
            ?? throw new InvalidOperationException("ConnectionStrings:ListenerHttp is required.");

        services.AddDbContext<ListenerHttpDbContext>(options => options.UseNpgsql(connectionString));
        services.AddHealthChecks()
            .AddDbContextCheck<ListenerHttpDbContext>("database");
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<TasksApiOptions>(configuration.GetSection(TasksApiOptions.SectionName));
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

        return services;
    }
}

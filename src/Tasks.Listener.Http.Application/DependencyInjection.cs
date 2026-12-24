using Microsoft.Extensions.DependencyInjection;
using Tasks.Listener.Http.Application.Events;

namespace Tasks.Listener.Http.Application;

/// <summary>
/// Registers HTTP listener application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application-layer services for the HTTP listener.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/>.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<EventIngestService>();
        services.AddScoped<EventQueryService>();
        return services;
    }
}

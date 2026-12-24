using Microsoft.Extensions.DependencyInjection;

namespace Tasks.Listener.Consumer.Application;

/// <summary>
/// Registers consumer listener application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application-layer services for the consumer listener.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services;
    }
}

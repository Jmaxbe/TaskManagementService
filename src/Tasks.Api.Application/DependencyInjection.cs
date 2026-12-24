using Microsoft.Extensions.DependencyInjection;

namespace Tasks.Api.Application;

/// <summary>
/// Registers Tasks API application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application-layer services for the Tasks API.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services;
    }
}

using Microsoft.Extensions.DependencyInjection;
using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Avatars;
using Tasks.Api.Application.Projects;
using Tasks.Api.Application.Tasks;
using Tasks.Api.Application.Users;

namespace Tasks.Api.Application;

/// <summary>
/// Registers Tasks API application services.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds application-layer services for the Tasks API.
    /// </summary>
    /// <param name="services"><see cref="IServiceCollection"/>.</param>
    /// <returns>The same service collection for chaining.</returns>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<AuthService>();
        services.AddScoped<UserAccessService>();
        services.AddScoped<UserAdminService>();
        services.AddScoped<UserQueryService>();
        services.AddScoped<AvatarService>();
        services.AddScoped<ProjectAccessService>();
        services.AddScoped<ProjectService>();
        services.AddScoped<ProjectMemberService>();
        services.AddScoped<TaskTypeService>();
        services.AddScoped<TaskAccessService>();
        services.AddScoped<TaskService>();
        services.AddScoped<CommentService>();
        services.AddSingleton<InviteEmailComposer>();
        return services;
    }
}

using Tasks.Api.Application.Auth;
using Tasks.Api.Application.Security;

namespace Tasks.Api.Middleware;

/// <summary>
/// Blocks authenticated users who must change their password, except allowed auth endpoints.
/// </summary>
public sealed class MustChangePasswordMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>
    /// Initializes a new instance of the <see cref="MustChangePasswordMiddleware"/> class.
    /// </summary>
    /// <param name="next"><see cref="RequestDelegate"/>.</param>
    public MustChangePasswordMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>
    /// Invokes the middleware.
    /// </summary>
    /// <param name="context"><see cref="HttpContext"/>.</param>
    /// <param name="access"><see cref="UserAccessService"/>.</param>
    /// <returns>A task that completes when the pipeline finishes.</returns>
    public async Task InvokeAsync(HttpContext context, UserAccessService access)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(access);
        if (context.User.Identity?.IsAuthenticated == true && !IsAnonymousAuthPath(context.Request.Path))
        {
            await access.EnsureAccessAsync(
                new HttpRequestPath(context.Request.Method, context.Request.Path.Value ?? string.Empty),
                context.RequestAborted).ConfigureAwait(false);
        }

        await _next(context).ConfigureAwait(false);
    }

    private static bool IsAnonymousAuthPath(PathString path)
    {
        var value = path.Value ?? string.Empty;
        return value.Equals("/api/v1/auth/login", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/v1/auth/refresh", StringComparison.OrdinalIgnoreCase)
            || value.Equals("/api/v1/auth/logout", StringComparison.OrdinalIgnoreCase);
    }
}

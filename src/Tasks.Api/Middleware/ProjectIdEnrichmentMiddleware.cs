using Serilog.Context;
using Tasks.Api.Auth;

namespace Tasks.Api.Middleware;

/// <summary>
/// Enriches logs with the project identifier from route values or the query string.
/// </summary>
public sealed class ProjectIdEnrichmentMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProjectIdEnrichmentMiddleware"/> class.
    /// </summary>
    /// <param name="next"><see cref="RequestDelegate"/>.</param>
    public ProjectIdEnrichmentMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>
    /// Invokes the middleware.
    /// </summary>
    /// <param name="context"><see cref="HttpContext"/>.</param>
    /// <returns>A task that completes when the pipeline finishes.</returns>
    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var projectId = HttpProjectId.From(context);
        if (projectId is null)
        {
            await _next(context).ConfigureAwait(false);
            return;
        }

        using (LogContext.PushProperty("ProjectId", projectId))
        {
            await _next(context).ConfigureAwait(false);
        }
    }
}

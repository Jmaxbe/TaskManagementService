using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Serilog.Context;

namespace Tasks.Listener.Consumer.Middleware;

/// <summary>
/// Enriches logs with the authenticated user identifier after authentication.
/// </summary>
public sealed class UserIdEnrichmentMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserIdEnrichmentMiddleware"/> class.
    /// </summary>
    /// <param name="next"><see cref="RequestDelegate"/>.</param>
    public UserIdEnrichmentMiddleware(RequestDelegate next)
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
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        using (LogContext.PushProperty("UserId", userId))
        {
            await _next(context).ConfigureAwait(false);
        }
    }
}

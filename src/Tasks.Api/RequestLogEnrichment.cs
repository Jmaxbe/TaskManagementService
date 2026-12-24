using Serilog;
using Tasks.Api.Auth;

namespace Tasks.Api;

/// <summary>
/// Copies authenticated user and correlation fields onto Serilog request-completion events.
/// </summary>
internal static class RequestLogEnrichment
{
    /// <summary>
    /// Adds request-completion diagnostic properties from the current HTTP context.
    /// </summary>
    /// <param name="diagnosticContext"><see cref="IDiagnosticContext"/>.</param>
    /// <param name="httpContext"><see cref="HttpContext"/>.</param>
    public static void Apply(IDiagnosticContext diagnosticContext, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(diagnosticContext);
        ArgumentNullException.ThrowIfNull(httpContext);
        diagnosticContext.Set("UserId", HttpUserId.From(httpContext));
        diagnosticContext.Set("CorrelationId", ReadItem(httpContext, "CorrelationId"));
        diagnosticContext.Set("RequestId", ReadItem(httpContext, "RequestId") ?? httpContext.TraceIdentifier);
        diagnosticContext.Set("TraceId", ReadItem(httpContext, "TraceId"));
        diagnosticContext.Set("SpanId", ReadItem(httpContext, "SpanId"));
        var projectId = HttpProjectId.From(httpContext);
        if (projectId is not null)
        {
            diagnosticContext.Set("ProjectId", projectId);
        }
    }

    private static string? ReadItem(HttpContext httpContext, string key)
    {
        return httpContext.Items.TryGetValue(key, out var value) ? value?.ToString() : null;
    }
}

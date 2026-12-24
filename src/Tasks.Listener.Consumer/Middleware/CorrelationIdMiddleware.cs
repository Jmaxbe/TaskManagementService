using System.Diagnostics;
using Serilog.Context;

namespace Tasks.Listener.Consumer.Middleware;

/// <summary>
/// Assigns a correlation identifier and enriches logs with request and trace identifiers.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    /// <summary>
    /// Correlation header name.
    /// </summary>
    public const string HeaderName = "X-Correlation-Id";

    private readonly RequestDelegate _next;

    /// <summary>
    /// Initializes a new instance of the <see cref="CorrelationIdMiddleware"/> class.
    /// </summary>
    /// <param name="next"><see cref="RequestDelegate"/>.</param>
    public CorrelationIdMiddleware(RequestDelegate next)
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
        var correlationId = context.Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        context.Response.Headers[HeaderName] = correlationId;
        var activity = Activity.Current;
        var requestId = context.TraceIdentifier;
        var traceId = activity?.TraceId.ToString();
        var spanId = activity?.SpanId.ToString();
        context.Items["CorrelationId"] = correlationId;
        context.Items["RequestId"] = requestId;
        context.Items["TraceId"] = traceId;
        context.Items["SpanId"] = spanId;
        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("RequestId", requestId))
        using (LogContext.PushProperty("TraceId", traceId))
        using (LogContext.PushProperty("SpanId", spanId))
        {
            await _next(context).ConfigureAwait(false);
        }
    }
}

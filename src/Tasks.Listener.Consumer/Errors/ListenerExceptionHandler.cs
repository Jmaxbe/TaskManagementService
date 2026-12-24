using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Tasks.Listener.Consumer.Application.Exceptions;

namespace Tasks.Listener.Consumer.Errors;

/// <summary>
/// Maps listener exceptions to ProblemDetails responses.
/// </summary>
public sealed class ListenerExceptionHandler : IExceptionHandler
{
    private readonly ILogger<ListenerExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListenerExceptionHandler"/> class.
    /// </summary>
    /// <param name="logger"><see cref="ILogger{ListenerExceptionHandler}"/>.</param>
    /// <param name="problemDetailsService"><see cref="IProblemDetailsService"/>.</param>
    public ListenerExceptionHandler(ILogger<ListenerExceptionHandler> logger, IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(exception);
        if (exception is not ListenerException listenerException)
        {
            _logger.LogError(exception, "Unhandled exception");
            return false;
        }

        httpContext.Response.StatusCode = listenerException.StatusCode;
        var problem = new ProblemDetails
        {
            Status = listenerException.StatusCode,
            Title = listenerException.Code,
            Detail = listenerException.Message,
            Type = $"https://httpstatuses.com/{listenerException.StatusCode}",
        };
        problem.Extensions["code"] = listenerException.Code;
        return await _problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
                Exception = exception,
            }).ConfigureAwait(false);
    }
}

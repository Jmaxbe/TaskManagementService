using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Tasks.Api.Application.Exceptions;
using Tasks.Api.Auth;

namespace Tasks.Api.Errors;

/// <summary>
/// Maps application exceptions to ProblemDetails responses.
/// </summary>
public sealed class AppExceptionHandler : IExceptionHandler
{
    private readonly ILogger<AppExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppExceptionHandler"/> class.
    /// </summary>
    /// <param name="logger"><see cref="ILogger{AppExceptionHandler}"/>.</param>
    /// <param name="problemDetailsService"><see cref="IProblemDetailsService"/>.</param>
    public AppExceptionHandler(ILogger<AppExceptionHandler> logger, IProblemDetailsService problemDetailsService)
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

        if (exception is not AppException appException)
        {
            _logger.LogError(exception, "Unhandled exception for user {UserId}", HttpUserId.From(httpContext));
            return false;
        }

        httpContext.Response.StatusCode = appException.StatusCode;
        var problem = new ProblemDetails
        {
            Status = appException.StatusCode,
            Title = appException.Code,
            Detail = appException.Message,
            Type = $"https://httpstatuses.com/{appException.StatusCode}",
        };
        problem.Extensions["code"] = appException.Code;
        if (appException is ValidationAppException validation)
        {
            problem.Extensions["errors"] = validation.Errors;
        }

        return await _problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
                Exception = exception,
            }).ConfigureAwait(false);
    }
}

namespace Tasks.Api.Auth;

/// <summary>
/// Reads a project identifier from route values or the query string.
/// </summary>
public static class HttpProjectId
{
    /// <summary>
    /// Gets <c>projectId</c> from route values, then project-route <c>id</c>, then the query string.
    /// </summary>
    /// <param name="httpContext"><see cref="HttpContext"/>.</param>
    /// <returns>Project identifier string, or <see langword="null"/>.</returns>
    public static string? From(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        return ReadRouteValue(httpContext, "projectId")
            ?? ReadProjectRouteId(httpContext)
            ?? ReadQueryValue(httpContext);
    }

    private static string? ReadProjectRouteId(HttpContext httpContext)
    {
        if (!httpContext.Request.Path.StartsWithSegments("/api/v1/projects"))
        {
            return null;
        }

        return ReadRouteValue(httpContext, "id");
    }

    private static string? ReadRouteValue(HttpContext httpContext, string key)
    {
        if (!httpContext.Request.RouteValues.TryGetValue(key, out var raw) || raw is null)
        {
            return null;
        }

        var text = raw.ToString();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static string? ReadQueryValue(HttpContext httpContext)
    {
        if (!httpContext.Request.Query.TryGetValue("projectId", out var values))
        {
            return null;
        }

        var text = values.FirstOrDefault();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }
}

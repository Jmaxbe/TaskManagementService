namespace Tasks.Api.Auth;

/// <summary>
/// Reads a project identifier from route values or the query string.
/// </summary>
public static class HttpProjectId
{
    /// <summary>
    /// Gets <c>projectId</c> from route values, then from the query string, when present.
    /// </summary>
    /// <param name="httpContext">Current HTTP context.</param>
    /// <returns>Project identifier string, or <see langword="null"/>.</returns>
    public static string? From(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        return ReadRouteValue(httpContext) ?? ReadQueryValue(httpContext);
    }

    private static string? ReadRouteValue(HttpContext httpContext)
    {
        if (!httpContext.Request.RouteValues.TryGetValue("projectId", out var raw) || raw is null)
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

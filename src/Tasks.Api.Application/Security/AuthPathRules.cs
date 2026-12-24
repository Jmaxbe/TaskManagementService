namespace Tasks.Api.Application.Security;

/// <summary>
/// Paths that remain available while <c>MustChangePassword</c> is set.
/// </summary>
public static class AuthPathRules
{
    /// <summary>
    /// Determines whether the request may proceed when the user must change the password.
    /// </summary>
    /// <param name="request"><see cref="HttpRequestPath"/>.</param>
    /// <returns><see langword="true"/> for <c>GET /api/v1/auth/me</c> and <c>POST /api/v1/auth/change-password</c>.</returns>
    public static bool IsAllowedDuringPasswordChange(HttpRequestPath request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var path = request.Path.TrimEnd('/');
        if (string.Equals(request.Method, "GET", StringComparison.OrdinalIgnoreCase)
            && string.Equals(path, "/api/v1/auth/me", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return string.Equals(request.Method, "POST", StringComparison.OrdinalIgnoreCase)
            && string.Equals(path, "/api/v1/auth/change-password", StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// HTTP method and path used for password-change gating.
/// </summary>
/// <param name="Method">HTTP method.</param>
/// <param name="Path">Request path.</param>
public sealed record HttpRequestPath(string Method, string Path);

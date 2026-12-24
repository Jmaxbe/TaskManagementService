using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Tasks.Listener.Consumer.Auth;

/// <summary>
/// Reads the authenticated user identifier from an HTTP context.
/// </summary>
public static class HttpUserId
{
    /// <summary>
    /// Gets the authenticated user identifier, or <see langword="null"/> when the request is anonymous.
    /// </summary>
    /// <param name="httpContext"><see cref="HttpContext"/>.</param>
    /// <returns>User identifier string, or <see langword="null"/>.</returns>
    public static string? From(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        var principal = httpContext.User;
        if (principal.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        return principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Tasks.Api.Application.Abstractions;

namespace Tasks.Api.Auth;

/// <summary>
/// Reads the authenticated user from the current HTTP context.
/// </summary>
public sealed class HttpCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    /// <summary>
    /// Initializes a new instance of the <see cref="HttpCurrentUser"/> class.
    /// </summary>
    /// <param name="httpContextAccessor"><see cref="IHttpContextAccessor"/>.</param>
    public HttpCurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    /// <inheritdoc />
    public bool IsAuthenticated => TryGetUserId(out _);

    /// <inheritdoc />
    public Guid UserId => TryGetUserId(out var userId)
        ? userId
        : throw new InvalidOperationException("The current request is not authenticated.");

    private bool TryGetUserId(out Guid userId)
    {
        userId = Guid.Empty;
        var principal = _httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(value, out userId);
    }
}

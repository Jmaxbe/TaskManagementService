using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Tasks.Listener.Http.IntegrationTests;

/// <summary>
/// Creates JWTs for listener integration tests.
/// </summary>
internal static class JwtTestTokens
{
    /// <summary>
    /// Creates a user JWT accepted by event read endpoints.
    /// </summary>
    /// <param name="userId">User identifier.</param>
    /// <returns>Signed JWT.</returns>
    public static string CreateUserToken(Guid userId)
    {
        return CreateToken(userId.ToString(), "Tasks.Api");
    }

    /// <summary>
    /// Creates a service JWT accepted by ingest.
    /// </summary>
    /// <returns>Signed JWT.</returns>
    public static string CreateServiceToken()
    {
        return CreateToken("tasks-api", "tasks-listener");
    }

    private static string CreateToken(string subject, string audience)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(HttpListenerWebApplicationFactory.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "Tasks.Api",
            audience: audience,
            claims: [new Claim(JwtRegisteredClaimNames.Sub, subject), new Claim(ClaimTypes.NameIdentifier, subject)],
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace Tasks.Listener.Consumer.IntegrationTests;

/// <summary>
/// Creates JWTs for consumer listener integration tests.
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
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ConsumerListenerWebApplicationFactory.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "Tasks.Api",
            audience: "Tasks.Api",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            ],
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

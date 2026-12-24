using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Infrastructure.Events;

namespace Tasks.Api.Infrastructure.Identity;

/// <summary>
/// Issues short-lived service JWTs for HTTP listener ingest.
/// </summary>
public sealed class ServiceTokenIssuer
{
    /// <summary>
    /// Audience accepted by listener ingest endpoints.
    /// </summary>
    public const string ListenerAudience = "tasks-listener";

    private readonly JwtOptions _jwt;
    private readonly EventDeliveryOptions _delivery;
    private readonly IClock _clock;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceTokenIssuer"/> class.
    /// </summary>
    /// <param name="jwt"><see cref="JwtOptions"/>.</param>
    /// <param name="delivery"><see cref="EventDeliveryOptions"/>.</param>
    /// <param name="clock"><see cref="IClock"/>.</param>
    public ServiceTokenIssuer(IOptions<JwtOptions> jwt, IOptions<EventDeliveryOptions> delivery, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(jwt);
        ArgumentNullException.ThrowIfNull(delivery);
        _jwt = jwt.Value;
        _delivery = delivery.Value;
        _clock = clock;
    }

    /// <summary>
    /// Creates a service JWT with audience <c>tasks-listener</c>.
    /// </summary>
    /// <returns>Signed JWT.</returns>
    public string CreateListenerToken()
    {
        if (string.IsNullOrWhiteSpace(_jwt.SigningKey) || _jwt.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Jwt:SigningKey must be configured and at least 32 characters.");
        }

        var now = _clock.UtcNow;
        var expires = now.AddMinutes(Math.Max(1, _delivery.ServiceTokenMinutes));
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, "tasks-api"),
            new Claim("token_use", "service"),
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: ListenerAudience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

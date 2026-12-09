using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using PartsOrderTracker.Api.Models;
using PartsOrderTracker.Api.Options;

namespace PartsOrderTracker.Api.Services;

public sealed record IssuedToken(string Token, DateTime ExpiresAtUtc);

// Issues the access tokens the UI sends back to this API. HS256 keeps the deployment
// self-contained: there is no identity provider and no token introspection endpoint.
public sealed class TokenService(IOptions<AuthOptions> options, TimeProvider timeProvider)
{
  private readonly AuthOptions settings = options.Value;

  public IssuedToken Issue(User user)
  {
    var now = timeProvider.GetUtcNow().UtcDateTime;
    var expiresAt = now.AddHours(settings.TokenLifetimeHours);

    var claims = new List<Claim>
    {
      new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
      new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
      new(JwtRegisteredClaimNames.UniqueName, user.Username),
      new("name", user.Username),
    };

    var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
    var token = new JwtSecurityToken(
      issuer: settings.Issuer,
      audience: settings.Audience,
      claims: claims,
      notBefore: now,
      expires: expiresAt,
      signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

    return new IssuedToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
  }
}

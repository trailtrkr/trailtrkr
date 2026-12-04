using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using TrailTrkr.Shared.Contracts;

namespace TrailTrkr.Api.Services;

public sealed class JwtTokenService(IConfiguration config)
{
    public AuthTokenResponse CreateToken(AuthenticatedUserDto user)
    {
        var issuer = config["Jwt:Issuer"] ?? "TrailTrkr.Api";
        var audience = config["Jwt:Audience"] ?? "TrailTrkr.Clients";
        var signingKey = config["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey is not configured.");
        var lifetimeMinutes = int.TryParse(config["Jwt:LifetimeMinutes"], out var mins) ? mins : 10080;

        var expires = DateTime.UtcNow.AddMinutes(lifetimeMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString("D")),
            new(ClaimTypes.NameIdentifier, user.Id.ToString("D")),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("D"))
        };

        foreach (var role in user.Roles)
            claims.Add(new Claim(ClaimTypes.Role, role));

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: credentials);

        return new AuthTokenResponse(
            AccessToken: new JwtSecurityTokenHandler().WriteToken(token),
            ExpiresAtUtc: expires,
            User: user);
    }
}

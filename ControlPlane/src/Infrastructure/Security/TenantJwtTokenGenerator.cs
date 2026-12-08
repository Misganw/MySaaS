using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Application.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Infrastructure.Security;

public class TenantJwtTokenGenerator : ITenantTokenGenerator
{
    private readonly TenantJwtOptions _options;

    public TenantJwtTokenGenerator(IOptions<TenantJwtOptions> options)
    {
        _options = options.Value;
    }

    public GeneratedTenantToken Generate(Guid userId, string email, Guid organizationId)
    {
        var now = DateTime.UtcNow;
        var expiresAt = now.AddMinutes(_options.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Email, email),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            // This claim identifies the tenant for subsequent requests.
            new("organization_id", organizationId.ToString()),
            new("user_type", "TenantUser"),
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));

        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: now,
            expires: expiresAt,
            signingCredentials: credentials
        );

        return new GeneratedTenantToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}

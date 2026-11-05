using System.Security.Claims;
using System.Text;
using Library.Application.Abstractions;
using Library.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Library.Infrastructure.Identity;

public class TokenService(IOptions<JwtOptions> options, IClock clock) : ITokenService
{
    private readonly JsonWebTokenHandler _handler = new();

    public TokenResult CreateToken(NguoiDung user, IEnumerable<string> roles)
    {
        var jwt = options.Value;
        var now = clock.UtcNow;
        var expiresAt = now.AddHours(jwt.ExpiresHours);

        // Tên claim giữ nguyên (sub, name, email, role) — khớp MapInboundClaims = false ở Program.cs.
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("name", user.HoTen),
            new("email", user.Email!),
            new("jti", Guid.NewGuid().ToString()),
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256),
        };

        return new TokenResult(_handler.CreateToken(descriptor), expiresAt);
    }
}

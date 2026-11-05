using Library.Domain.Entities;

namespace Library.Application.Abstractions;

public record TokenResult(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    /// <summary>Tạo JWT (HMAC-SHA256) với claims sub, name, email, role, jti.</summary>
    TokenResult CreateToken(NguoiDung user, IEnumerable<string> roles);
}

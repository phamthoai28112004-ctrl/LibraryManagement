using Library.Domain.Enums;

namespace Library.Application.Features.Auth.Dtos;

public record LoginRequest(string TenDangNhap, string MatKhau);

public record RegisterRequest(
    string TenDangNhap,
    string Email,
    string MatKhau,
    string HoTen,
    string SoGiayTo,
    LoaiBanDoc LoaiBanDoc,
    string? SoDienThoai = null,
    DateOnly? NgaySinh = null);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string MatKhauMoi);

public record ChangePasswordRequest(string MatKhauCu, string MatKhauMoi);

public record UserInfoDto(int MaNguoiDung, string HoTen, string Email, IReadOnlyList<string> Roles);

public record LoginResponse(string Token, DateTime ExpiresAt, UserInfoDto User);

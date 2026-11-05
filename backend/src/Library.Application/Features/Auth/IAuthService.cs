using Library.Application.Features.Auth.Dtos;

namespace Library.Application.Features.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);

    /// <summary>Tạo tài khoản BanDoc; liên kết BanDoc cùng SoGiayTo nếu chưa có tài khoản.</summary>
    Task<UserInfoDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default);

    /// <summary>Luôn hoàn tất không lỗi, dù email có tồn tại hay không.</summary>
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default);
}

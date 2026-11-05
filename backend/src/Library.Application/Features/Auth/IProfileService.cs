using Library.Application.Features.Auth.Dtos;

namespace Library.Application.Features.Auth;

/// <summary>Hồ sơ của người dùng đang đăng nhập (GET/PUT /api/me).</summary>
public interface IProfileService
{
    Task<ProfileDto> GetAsync(CancellationToken cancellationToken = default);

    Task<ProfileDto> UpdateAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default);
}

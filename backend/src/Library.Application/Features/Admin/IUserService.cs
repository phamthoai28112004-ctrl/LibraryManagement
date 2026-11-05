using Library.Application.Common;
using Library.Application.Features.Admin.Dtos;

namespace Library.Application.Features.Admin;

/// <summary>Quản lý tài khoản (chỉ Admin): /api/users.</summary>
public interface IUserService
{
    Task<PagedResult<UserDto>> ListAsync(UserListQuery query, CancellationToken cancellationToken = default);

    Task<UserDto> CreateThuThuAsync(CreateUserRequest request, CancellationToken cancellationToken = default);

    Task<UserDto> UpdateRolesAsync(int id, UpdateRolesRequest request, CancellationToken cancellationToken = default);

    Task LockAsync(int id, CancellationToken cancellationToken = default);

    Task UnlockAsync(int id, CancellationToken cancellationToken = default);

    Task ResetPasswordAsync(int id, ResetUserPasswordRequest request, CancellationToken cancellationToken = default);
}

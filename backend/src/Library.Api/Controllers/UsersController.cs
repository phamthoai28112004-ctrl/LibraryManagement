using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Admin.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Policy = "ChiAdmin")]
public class UsersController(IUserService userService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> List([FromQuery] UserListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await userService.ListAsync(query, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<UserDto>>> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await userService.CreateThuThuAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(user, "Tạo tài khoản thủ thư thành công."));
    }

    [HttpPut("{id:int}/roles")]
    public async Task<ActionResult<ApiResponse<UserDto>>> UpdateRoles(int id, UpdateRolesRequest request, CancellationToken ct)
        => ApiResponse.Ok(await userService.UpdateRolesAsync(id, request, ct), "Cập nhật vai trò thành công.");

    [HttpPut("{id:int}/lock")]
    public async Task<ActionResult<ApiResponse<object>>> Lock(int id, CancellationToken ct)
    {
        await userService.LockAsync(id, ct);
        return ApiResponse.Ok("Đã khóa tài khoản.");
    }

    [HttpPut("{id:int}/unlock")]
    public async Task<ActionResult<ApiResponse<object>>> Unlock(int id, CancellationToken ct)
    {
        await userService.UnlockAsync(id, ct);
        return ApiResponse.Ok("Đã mở khóa tài khoản.");
    }

    [HttpPut("{id:int}/reset-password")]
    public async Task<ActionResult<ApiResponse<object>>> ResetPassword(int id, ResetUserPasswordRequest request, CancellationToken ct)
    {
        await userService.ResetPasswordAsync(id, request, ct);
        return ApiResponse.Ok("Đã đặt lại mật khẩu.");
    }
}

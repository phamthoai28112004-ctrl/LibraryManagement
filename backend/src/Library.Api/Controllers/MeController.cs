using Library.Api.Common;
using Library.Application.Features.Auth;
using Library.Application.Features.Auth.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController(IProfileService profileService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Get(CancellationToken ct)
        => ApiResponse.Ok(await profileService.GetAsync(ct));

    [HttpPut]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Update(UpdateProfileRequest request, CancellationToken ct)
        => ApiResponse.Ok(await profileService.UpdateAsync(request, ct), "Cập nhật hồ sơ thành công.");
}

using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Auth;
using Library.Application.Features.Auth.Dtos;
using Library.Application.Features.Fees;
using Library.Application.Features.Fees.Dtos;
using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Library.Application.Features.Notifications;
using Library.Application.Features.Notifications.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/me")]
[Authorize]
public class MeController(
    IProfileService profileService,
    INotificationService notificationService,
    ILoanService loanService,
    IFeeService feeService) : ControllerBase
{
    [HttpGet("loans")]
    [Authorize(Roles = "BanDoc")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<SachDangMuonDto>>>> Loans(CancellationToken ct)
        => ApiResponse.Ok(await loanService.ListMyLoansAsync(ct));

    [HttpGet("history")]
    [Authorize(Roles = "BanDoc")]
    public async Task<ActionResult<ApiResponse<PagedResult<LichSuMuonDto>>>> History([FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await loanService.ListMyHistoryAsync(query, ct));

    [HttpGet("fees")]
    [Authorize(Roles = "BanDoc")]
    public async Task<ActionResult<ApiResponse<PagedResult<KhoanPhiDto>>>> Fees([FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await feeService.ListMineAsync(query, ct));

    [HttpGet("notifications")]
    public async Task<ActionResult<ApiResponse<DanhSachThongBaoDto>>> Notifications([FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await notificationService.ListMineAsync(query, ct));

    [HttpPut("notifications/{id:int}/read")]
    public async Task<ActionResult<ApiResponse<object>>> ReadNotification(int id, CancellationToken ct)
    {
        await notificationService.MarkReadAsync(id, ct);
        return ApiResponse.Ok("Đã đánh dấu đã đọc.");
    }

    [HttpPut("notifications/read-all")]
    public async Task<ActionResult<ApiResponse<object>>> ReadAllNotifications(CancellationToken ct)
    {
        await notificationService.MarkAllReadAsync(ct);
        return ApiResponse.Ok("Đã đánh dấu tất cả là đã đọc.");
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Get(CancellationToken ct)
        => ApiResponse.Ok(await profileService.GetAsync(ct));

    [HttpPut]
    public async Task<ActionResult<ApiResponse<ProfileDto>>> Update(UpdateProfileRequest request, CancellationToken ct)
        => ApiResponse.Ok(await profileService.UpdateAsync(request, ct), "Cập nhật hồ sơ thành công.");
}

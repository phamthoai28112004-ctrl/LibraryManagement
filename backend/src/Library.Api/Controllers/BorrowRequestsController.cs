using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.BorrowRequests;
using Library.Application.Features.BorrowRequests.Dtos;
using Library.Application.Features.Loans.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/borrow-requests")]
public class BorrowRequestsController(IBorrowRequestService borrowRequestService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "BanDoc")]
    public async Task<ActionResult<ApiResponse<YeuCauMuonDto>>> Create(TaoYeuCauMuonRequest request, CancellationToken ct)
    {
        var yeuCau = await borrowRequestService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(yeuCau, "Đăng ký mượn thành công. Vui lòng đến thư viện nhận sách."));
    }

    [HttpGet("me")]
    [Authorize(Roles = "BanDoc")]
    public async Task<ActionResult<ApiResponse<PagedResult<YeuCauMuonDto>>>> ListMine([FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await borrowRequestService.ListMineAsync(query, ct));

    [HttpGet]
    [Authorize(Policy = "ThuThuTroLen")]
    public async Task<ActionResult<ApiResponse<PagedResult<YeuCauMuonDto>>>> List([FromQuery] BorrowRequestListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await borrowRequestService.ListAsync(query, ct));

    /// <summary>Giao sách theo yêu cầu: lập phiếu mượn nguồn trực tuyến.</summary>
    [HttpPost("{id:int}/fulfill")]
    [Authorize(Policy = "ThuThuTroLen")]
    public async Task<ActionResult<ApiResponse<PhieuMuonDto>>> Fulfill(int id, CancellationToken ct)
    {
        var phieu = await borrowRequestService.FulfillAsync(id, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(phieu, "Đã giao sách và lập phiếu mượn."));
    }

    /// <summary>Bạn đọc hủy yêu cầu của mình; thủ thư/admin hủy được mọi yêu cầu (quyền sở hữu kiểm tra trong service).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,ThuThu,BanDoc")]
    public async Task<ActionResult<ApiResponse<object>>> Cancel(int id, CancellationToken ct)
    {
        await borrowRequestService.CancelAsync(id, ct);
        return ApiResponse.Ok("Đã hủy yêu cầu mượn.");
    }
}

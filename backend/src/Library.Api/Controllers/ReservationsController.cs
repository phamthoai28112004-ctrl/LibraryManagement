using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Reservations;
using Library.Application.Features.Reservations.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/reservations")]
public class ReservationsController(IReservationService reservationService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "BanDoc")]
    public async Task<ActionResult<ApiResponse<KetQuaDatTruocDto>>> Create(TaoDatTruocRequest request, CancellationToken ct)
    {
        var ketQua = await reservationService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(ketQua, "Đặt trước thành công."));
    }

    [HttpGet("me")]
    [Authorize(Roles = "BanDoc")]
    public async Task<ActionResult<ApiResponse<PagedResult<DatTruocDto>>>> ListMine([FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await reservationService.ListMineAsync(query, ct));

    [HttpGet]
    [Authorize(Policy = "ThuThuTroLen")]
    public async Task<ActionResult<ApiResponse<PagedResult<DatTruocDto>>>> List([FromQuery] ReservationListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await reservationService.ListAsync(query, ct));

    /// <summary>Bạn đọc hủy đặt trước của mình; thủ thư/admin hủy được mọi đặt trước (quyền sở hữu kiểm tra trong service).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,ThuThu,BanDoc")]
    public async Task<ActionResult<ApiResponse<object>>> Cancel(int id, CancellationToken ct)
    {
        await reservationService.CancelAsync(id, ct);
        return ApiResponse.Ok("Đã hủy đặt trước.");
    }
}

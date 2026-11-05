using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Fees;
using Library.Application.Features.Fees.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/fees")]
[Authorize(Policy = "ThuThuTroLen")]
public class FeesController(IFeeService feeService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<KhoanPhiDto>>>> List([FromQuery] FeeListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await feeService.ListAsync(query, ct));

    [HttpPut("{id:int}/pay")]
    public async Task<ActionResult<ApiResponse<KhoanPhiDto>>> Pay(int id, CancellationToken ct)
        => ApiResponse.Ok(await feeService.PayAsync(id, ct), "Đã thu phí.");

    [HttpPut("{id:int}/waive")]
    [Authorize(Policy = "ChiAdmin")]
    public async Task<ActionResult<ApiResponse<KhoanPhiDto>>> Waive(int id, MienPhiRequest request, CancellationToken ct)
        => ApiResponse.Ok(await feeService.WaiveAsync(id, request, ct), "Đã miễn phí.");
}

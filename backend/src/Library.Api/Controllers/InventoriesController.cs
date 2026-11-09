using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Inventory;
using Library.Application.Features.Inventory.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/inventories")]
[Authorize(Policy = "ThuThuTroLen")]
public class InventoriesController(IInventoryService inventoryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<DotKiemKeDto>>>> List([FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await inventoryService.ListAsync(query, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<DotKiemKeDto>>> Create(TaoDotKiemKeRequest request, CancellationToken ct)
    {
        var dot = await inventoryService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(dot, "Đã tạo đợt kiểm kê."));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<DotKiemKeChiTietDto>>> Get(int id, [FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await inventoryService.GetAsync(id, query, ct));

    [HttpPost("{id:int}/scan")]
    public async Task<ActionResult<ApiResponse<KetQuaQuetKiemKeDto>>> Scan(int id, QuetKiemKeRequest request, CancellationToken ct)
        => ApiResponse.Ok(await inventoryService.ScanAsync(id, request, ct));

    [HttpPost("{id:int}/complete")]
    public async Task<ActionResult<ApiResponse<KetQuaHoanTatKiemKeDto>>> Complete(int id, HoanTatKiemKeRequest request, CancellationToken ct)
        => ApiResponse.Ok(await inventoryService.CompleteAsync(id, request, ct), "Đã hoàn tất đợt kiểm kê.");
}

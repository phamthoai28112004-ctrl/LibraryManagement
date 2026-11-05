using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Catalog;
using Library.Application.Features.Catalog.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/publishers")]
[Authorize(Policy = "ThuThuTroLen")]
public class PublishersController(IPublisherService publisherService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<NhaXuatBanDto>>>> List([FromQuery] CatalogListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await publisherService.ListAsync(query, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<NhaXuatBanDto>>> Create(LuuNhaXuatBanRequest request, CancellationToken ct)
    {
        var dto = await publisherService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(dto, "Thêm nhà xuất bản thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<NhaXuatBanDto>>> Update(int id, LuuNhaXuatBanRequest request, CancellationToken ct)
        => ApiResponse.Ok(await publisherService.UpdateAsync(id, request, ct), "Cập nhật nhà xuất bản thành công.");

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct)
    {
        await publisherService.DeleteAsync(id, ct);
        return ApiResponse.Ok("Đã xóa nhà xuất bản.");
    }
}

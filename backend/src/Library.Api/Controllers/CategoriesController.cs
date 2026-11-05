using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Catalog;
using Library.Application.Features.Catalog.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/categories")]
[Authorize(Policy = "ThuThuTroLen")]
public class CategoriesController(ICategoryService categoryService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<TheLoaiDto>>>> List([FromQuery] CatalogListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await categoryService.ListAsync(query, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TheLoaiDto>>> Create(LuuTheLoaiRequest request, CancellationToken ct)
    {
        var dto = await categoryService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(dto, "Thêm thể loại thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<TheLoaiDto>>> Update(int id, LuuTheLoaiRequest request, CancellationToken ct)
        => ApiResponse.Ok(await categoryService.UpdateAsync(id, request, ct), "Cập nhật thể loại thành công.");

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct)
    {
        await categoryService.DeleteAsync(id, ct);
        return ApiResponse.Ok("Đã xóa thể loại.");
    }
}

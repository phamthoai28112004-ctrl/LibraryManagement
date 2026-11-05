using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Catalog;
using Library.Application.Features.Catalog.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/authors")]
[Authorize(Policy = "ThuThuTroLen")]
public class AuthorsController(IAuthorService authorService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<TacGiaDto>>>> List([FromQuery] CatalogListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await authorService.ListAsync(query, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TacGiaDto>>> Create(LuuTacGiaRequest request, CancellationToken ct)
    {
        var dto = await authorService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(dto, "Thêm tác giả thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<TacGiaDto>>> Update(int id, LuuTacGiaRequest request, CancellationToken ct)
        => ApiResponse.Ok(await authorService.UpdateAsync(id, request, ct), "Cập nhật tác giả thành công.");

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Delete(int id, CancellationToken ct)
    {
        await authorService.DeleteAsync(id, ct);
        return ApiResponse.Ok("Đã xóa tác giả.");
    }
}

using Library.Api.Common;
using Library.Application.Features.Books;
using Library.Application.Features.Books.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/copies")]
[Authorize(Policy = "ThuThuTroLen")]
public class CopiesController(ICopyService copyService) : ControllerBase
{
    [HttpGet("by-code/{maCaBiet}")]
    public async Task<ActionResult<ApiResponse<BanSaoDto>>> GetByCode(string maCaBiet, CancellationToken ct)
        => ApiResponse.Ok(await copyService.GetByCodeAsync(maCaBiet, ct));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<BanSaoDto>>> Update(int id, CapNhatBanSaoRequest request, CancellationToken ct)
        => ApiResponse.Ok(await copyService.UpdateAsync(id, request, ct), "Cập nhật bản sao thành công.");
}

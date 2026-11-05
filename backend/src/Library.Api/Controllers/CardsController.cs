using Library.Api.Common;
using Library.Application.Features.Readers;
using Library.Application.Features.Readers.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/cards")]
[Authorize(Policy = "ThuThuTroLen")]
public class CardsController(IReaderService readerService) : ControllerBase
{
    [HttpPut("{id:int}/renew")]
    public async Task<ActionResult<ApiResponse<TheThuVienDto>>> Renew(int id, CancellationToken ct)
        => ApiResponse.Ok(await readerService.RenewCardAsync(id, ct), "Đã gia hạn thẻ.");

    [HttpPut("{id:int}/lock")]
    public async Task<ActionResult<ApiResponse<TheThuVienDto>>> Lock(int id, KhoaTheRequest request, CancellationToken ct)
        => ApiResponse.Ok(await readerService.LockCardAsync(id, request, ct), "Đã khóa thẻ.");

    [HttpPut("{id:int}/unlock")]
    public async Task<ActionResult<ApiResponse<TheThuVienDto>>> Unlock(int id, CancellationToken ct)
        => ApiResponse.Ok(await readerService.UnlockCardAsync(id, ct), "Đã mở khóa thẻ.");
}

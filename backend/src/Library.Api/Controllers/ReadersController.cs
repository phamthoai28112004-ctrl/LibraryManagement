using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Readers;
using Library.Application.Features.Readers.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/readers")]
[Authorize(Policy = "ThuThuTroLen")]
public class ReadersController(IReaderService readerService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ReaderListItemDto>>>> List([FromQuery] ReaderListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await readerService.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ReaderDetailDto>>> Get(int id, CancellationToken ct)
        => ApiResponse.Ok(await readerService.GetAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ReaderDetailDto>>> Create(LuuBanDocRequest request, CancellationToken ct)
    {
        var dto = await readerService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(dto, "Thêm bạn đọc thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<ReaderDetailDto>>> Update(int id, LuuBanDocRequest request, CancellationToken ct)
        => ApiResponse.Ok(await readerService.UpdateAsync(id, request, ct), "Cập nhật bạn đọc thành công.");

    /// <summary>Cấp thẻ mới; thẻ hiện tại (nếu có) chuyển sang DaThayThe.</summary>
    [HttpPost("{id:int}/cards")]
    public async Task<ActionResult<ApiResponse<TheThuVienDto>>> IssueCard(int id, CancellationToken ct)
    {
        var the = await readerService.IssueCardAsync(id, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(the, "Đã cấp thẻ thư viện mới."));
    }
}

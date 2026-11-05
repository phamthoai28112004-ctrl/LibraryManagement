using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Books;
using Library.Application.Features.Books.Dtos;
using Library.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/books")]
[Authorize(Policy = "ThuThuTroLen")]
public class BooksController(IBookService bookService, ICopyService copyService) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PagedResult<BookListItemDto>>>> Search([FromQuery] BookListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await bookService.SearchAsync(query, ct));

    /// <summary>Sách được mượn nhiều nhất trong 30 ngày gần nhất (tối đa 50).</summary>
    [HttpGet("top")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<TopBookDto>>>> Top([FromQuery] int top = 10, CancellationToken ct = default)
        => ApiResponse.Ok(await bookService.TopAsync(top, ct));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<BookDetailDto>>> Get(int id, CancellationToken ct)
        => ApiResponse.Ok(await bookService.GetAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<BookDetailDto>>> Create(LuuDauSachRequest request, CancellationToken ct)
    {
        var dto = await bookService.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(dto, "Thêm đầu sách thành công."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<BookDetailDto>>> Update(int id, LuuDauSachRequest request, CancellationToken ct)
        => ApiResponse.Ok(await bookService.UpdateAsync(id, request, ct), "Cập nhật đầu sách thành công.");

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<XoaDauSachResultDto>>> Delete(int id, CancellationToken ct)
    {
        var result = await bookService.DeleteAsync(id, ct);
        return ApiResponse.Ok(result, result.XoaCung
            ? "Đã xóa đầu sách."
            : "Đầu sách đã từng phát sinh giao dịch nên được ẩn khỏi tra cứu (xóa mềm).");
    }

    [HttpPost("{id:int}/cover")]
    public async Task<ActionResult<ApiResponse<AnhBiaDto>>> UploadCover(int id, IFormFile? file, CancellationToken ct)
    {
        if (file is null) throw new BusinessRuleException("Chưa chọn tệp ảnh bìa (trường \"file\").");

        await using var stream = file.OpenReadStream();
        var dto = await bookService.UploadCoverAsync(id, new FileUpload(stream, file.FileName, file.ContentType, file.Length), ct);
        return ApiResponse.Ok(dto, "Đã cập nhật ảnh bìa.");
    }

    [HttpGet("{id:int}/copies")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BanSaoDto>>>> ListCopies(int id, CancellationToken ct)
        => ApiResponse.Ok(await copyService.ListByBookAsync(id, ct));

    [HttpPost("{id:int}/copies")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BanSaoDto>>>> CreateCopies(int id, TaoBanSaoRequest request, CancellationToken ct)
    {
        var copies = await copyService.CreateAsync(id, request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(copies, $"Đã nhập {copies.Count} bản sao."));
    }
}

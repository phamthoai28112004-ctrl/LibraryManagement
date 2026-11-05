using Library.Application.Common;
using Library.Application.Features.Books.Dtos;

namespace Library.Application.Features.Books;

public interface IBookService
{
    /// <summary>Tra cứu công khai: bỏ qua đầu sách đã xóa mềm.</summary>
    Task<PagedResult<BookListItemDto>> SearchAsync(BookListQuery query, CancellationToken cancellationToken = default);

    Task<BookDetailDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Sách được mượn nhiều nhất trong 30 ngày gần nhất (trang chủ).</summary>
    Task<IReadOnlyList<TopBookDto>> TopAsync(int top, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">ISBN đã tồn tại.</exception>
    Task<BookDetailDto> CreateAsync(LuuDauSachRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">ISBN đã tồn tại.</exception>
    Task<BookDetailDto> UpdateAsync(int id, LuuDauSachRequest request, CancellationToken cancellationToken = default);

    /// <summary>Xóa cứng nếu chưa từng phát sinh mượn/đặt/kiểm kê; ngược lại xóa mềm (<c>DaXoa = true</c>).</summary>
    Task<XoaDauSachResultDto> DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<AnhBiaDto> UploadCoverAsync(int id, FileUpload file, CancellationToken cancellationToken = default);
}

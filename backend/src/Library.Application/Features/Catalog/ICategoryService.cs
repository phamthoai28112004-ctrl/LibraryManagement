using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;

namespace Library.Application.Features.Catalog;

public interface ICategoryService
{
    Task<PagedResult<TheLoaiDto>> ListAsync(CatalogListQuery query, CancellationToken cancellationToken = default);
    Task<TheLoaiDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">Tên thể loại đã tồn tại.</exception>
    Task<TheLoaiDto> CreateAsync(LuuTheLoaiRequest request, CancellationToken cancellationToken = default);
    Task<TheLoaiDto> UpdateAsync(int id, LuuTheLoaiRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">Thể loại đang được dùng trong đầu sách.</exception>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

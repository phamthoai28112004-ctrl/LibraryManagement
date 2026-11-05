using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;

namespace Library.Application.Features.Catalog;

public interface IAuthorService
{
    Task<PagedResult<TacGiaDto>> ListAsync(CatalogListQuery query, CancellationToken cancellationToken = default);
    Task<TacGiaDto> GetAsync(int id, CancellationToken cancellationToken = default);
    Task<TacGiaDto> CreateAsync(LuuTacGiaRequest request, CancellationToken cancellationToken = default);
    Task<TacGiaDto> UpdateAsync(int id, LuuTacGiaRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">Tác giả đang được dùng trong đầu sách.</exception>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

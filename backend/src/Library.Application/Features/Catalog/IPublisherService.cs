using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;

namespace Library.Application.Features.Catalog;

public interface IPublisherService
{
    Task<PagedResult<NhaXuatBanDto>> ListAsync(CatalogListQuery query, CancellationToken cancellationToken = default);
    Task<NhaXuatBanDto> GetAsync(int id, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">Tên NXB đã tồn tại.</exception>
    Task<NhaXuatBanDto> CreateAsync(LuuNhaXuatBanRequest request, CancellationToken cancellationToken = default);
    Task<NhaXuatBanDto> UpdateAsync(int id, LuuNhaXuatBanRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="Library.Domain.Exceptions.ConflictException">NXB đang được dùng trong đầu sách.</exception>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

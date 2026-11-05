using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Catalog;

public class PublisherService(IAppDbContext db) : IPublisherService
{
    public Task<PagedResult<NhaXuatBanDto>> ListAsync(CatalogListQuery query, CancellationToken cancellationToken = default)
    {
        var nxbs = db.NhaXuatBans.AsNoTracking();
        if (query.Keyword.ChuanHoaTuKhoa() is { } keyword)
            nxbs = nxbs.Where(x => x.TenNXB.Contains(keyword));

        return CatalogListing.ToPagedAsync(
            nxbs.OrderBy(x => x.TenNXB).ThenBy(x => x.MaNXB).Select(CatalogMappings.NhaXuatBanDtoExpr),
            query, cancellationToken);
    }

    public async Task<NhaXuatBanDto> GetAsync(int id, CancellationToken cancellationToken = default)
        => await db.NhaXuatBans.AsNoTracking().Where(x => x.MaNXB == id).Select(CatalogMappings.NhaXuatBanDtoExpr)
               .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException("Không tìm thấy nhà xuất bản.");

    public async Task<NhaXuatBanDto> CreateAsync(LuuNhaXuatBanRequest request, CancellationToken cancellationToken = default)
    {
        await KiemTraTrungTenAsync(request.TenNXB.Trim(), null, cancellationToken);

        var entity = new NhaXuatBan();
        Gan(entity, request);
        db.NhaXuatBans.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(entity.MaNXB, cancellationToken);
    }

    public async Task<NhaXuatBanDto> UpdateAsync(int id, LuuNhaXuatBanRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await db.NhaXuatBans.FirstOrDefaultAsync(x => x.MaNXB == id, cancellationToken)
                     ?? throw new NotFoundException("Không tìm thấy nhà xuất bản.");
        await KiemTraTrungTenAsync(request.TenNXB.Trim(), id, cancellationToken);

        Gan(entity, request);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await db.NhaXuatBans.FirstOrDefaultAsync(x => x.MaNXB == id, cancellationToken)
                     ?? throw new NotFoundException("Không tìm thấy nhà xuất bản.");

        // Tính cả đầu sách đã xóa mềm vì FK vẫn còn.
        var soDauSach = await db.DauSachs.CountAsync(x => x.MaNXB == id, cancellationToken);
        if (soDauSach > 0)
            throw new ConflictException($"Không thể xóa: nhà xuất bản đang được dùng trong {soDauSach} đầu sách.");

        db.NhaXuatBans.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task KiemTraTrungTenAsync(string ten, int? boQuaId, CancellationToken cancellationToken)
    {
        if (await db.NhaXuatBans.AnyAsync(x => x.TenNXB == ten && x.MaNXB != boQuaId, cancellationToken))
            throw new ConflictException("Tên nhà xuất bản đã tồn tại.");
    }

    private static void Gan(NhaXuatBan entity, LuuNhaXuatBanRequest r)
    {
        entity.TenNXB = r.TenNXB.Trim();
        entity.DiaChi = r.DiaChi.Gon();
        entity.SoDienThoai = r.SoDienThoai.Gon();
        entity.Email = r.Email.Gon();
    }
}

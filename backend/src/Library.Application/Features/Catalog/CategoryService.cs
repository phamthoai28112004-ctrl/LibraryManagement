using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Catalog;

public class CategoryService(IAppDbContext db) : ICategoryService
{
    public Task<PagedResult<TheLoaiDto>> ListAsync(CatalogListQuery query, CancellationToken cancellationToken = default)
    {
        var theLoais = db.TheLoais.AsNoTracking();
        if (query.Keyword.ChuanHoaTuKhoa() is { } keyword)
            theLoais = theLoais.Where(x => x.TenTheLoai.Contains(keyword));

        return CatalogListing.ToPagedAsync(
            theLoais.OrderBy(x => x.TenTheLoai).ThenBy(x => x.MaTheLoai).Select(CatalogMappings.TheLoaiDtoExpr),
            query, cancellationToken);
    }

    public async Task<TheLoaiDto> GetAsync(int id, CancellationToken cancellationToken = default)
        => await db.TheLoais.AsNoTracking().Where(x => x.MaTheLoai == id).Select(CatalogMappings.TheLoaiDtoExpr)
               .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException("Không tìm thấy thể loại.");

    public async Task<TheLoaiDto> CreateAsync(LuuTheLoaiRequest request, CancellationToken cancellationToken = default)
    {
        await KiemTraTrungTenAsync(request.TenTheLoai.Trim(), null, cancellationToken);

        var entity = new TheLoai { TenTheLoai = request.TenTheLoai.Trim(), MoTa = request.MoTa.Gon() };
        db.TheLoais.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(entity.MaTheLoai, cancellationToken);
    }

    public async Task<TheLoaiDto> UpdateAsync(int id, LuuTheLoaiRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await db.TheLoais.FirstOrDefaultAsync(x => x.MaTheLoai == id, cancellationToken)
                     ?? throw new NotFoundException("Không tìm thấy thể loại.");
        await KiemTraTrungTenAsync(request.TenTheLoai.Trim(), id, cancellationToken);

        entity.TenTheLoai = request.TenTheLoai.Trim();
        entity.MoTa = request.MoTa.Gon();
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await db.TheLoais.FirstOrDefaultAsync(x => x.MaTheLoai == id, cancellationToken)
                     ?? throw new NotFoundException("Không tìm thấy thể loại.");

        // Tính cả đầu sách đã xóa mềm vì FK vẫn còn.
        var soDauSach = await db.DauSachs.CountAsync(x => x.MaTheLoai == id, cancellationToken);
        if (soDauSach > 0)
            throw new ConflictException($"Không thể xóa: thể loại đang được dùng trong {soDauSach} đầu sách.");

        db.TheLoais.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task KiemTraTrungTenAsync(string ten, int? boQuaId, CancellationToken cancellationToken)
    {
        if (await db.TheLoais.AnyAsync(x => x.TenTheLoai == ten && x.MaTheLoai != boQuaId, cancellationToken))
            throw new ConflictException("Tên thể loại đã tồn tại.");
    }
}

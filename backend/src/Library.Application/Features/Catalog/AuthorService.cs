using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Catalog;

public class AuthorService(IAppDbContext db) : IAuthorService
{
    public Task<PagedResult<TacGiaDto>> ListAsync(CatalogListQuery query, CancellationToken cancellationToken = default)
    {
        var tacGias = db.TacGias.AsNoTracking();
        if (query.Keyword.ChuanHoaTuKhoa() is { } keyword)
            tacGias = tacGias.Where(x => x.TenTacGia.Contains(keyword) || (x.QuocTich != null && x.QuocTich.Contains(keyword)));

        return CatalogListing.ToPagedAsync(
            tacGias.OrderBy(x => x.TenTacGia).ThenBy(x => x.MaTacGia).Select(CatalogMappings.TacGiaDtoExpr),
            query, cancellationToken);
    }

    public async Task<TacGiaDto> GetAsync(int id, CancellationToken cancellationToken = default)
        => await db.TacGias.AsNoTracking().Where(x => x.MaTacGia == id).Select(CatalogMappings.TacGiaDtoExpr)
               .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException("Không tìm thấy tác giả.");

    public async Task<TacGiaDto> CreateAsync(LuuTacGiaRequest request, CancellationToken cancellationToken = default)
    {
        var entity = new TacGia();
        Gan(entity, request);
        db.TacGias.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(entity.MaTacGia, cancellationToken);
    }

    public async Task<TacGiaDto> UpdateAsync(int id, LuuTacGiaRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await db.TacGias.FirstOrDefaultAsync(x => x.MaTacGia == id, cancellationToken)
                     ?? throw new NotFoundException("Không tìm thấy tác giả.");
        Gan(entity, request);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await db.TacGias.FirstOrDefaultAsync(x => x.MaTacGia == id, cancellationToken)
                     ?? throw new NotFoundException("Không tìm thấy tác giả.");

        var soDauSach = await db.DauSachTacGias.CountAsync(x => x.MaTacGia == id, cancellationToken);
        if (soDauSach > 0)
            throw new ConflictException($"Không thể xóa: tác giả đang được dùng trong {soDauSach} đầu sách.");

        db.TacGias.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void Gan(TacGia entity, LuuTacGiaRequest r)
    {
        entity.TenTacGia = r.TenTacGia.Trim();
        entity.NamSinh = (short?)r.NamSinh;
        entity.QuocTich = r.QuocTich.Gon();
        entity.TieuSu = r.TieuSu.Gon();
    }
}

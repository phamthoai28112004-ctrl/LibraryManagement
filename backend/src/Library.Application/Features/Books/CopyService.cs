using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Books.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Books;

public class CopyService(IAppDbContext db, IClock clock) : ICopyService
{
    private static readonly TrangThaiBanSao[] TrangThaiChoPhepDoi =
        [TrangThaiBanSao.SanSang, TrangThaiBanSao.HuHong, TrangThaiBanSao.ThanhLy, TrangThaiBanSao.Mat];

    public async Task<IReadOnlyList<BanSaoDto>> ListByBookAsync(int maDauSach, CancellationToken cancellationToken = default)
    {
        if (!await db.DauSachs.AnyAsync(x => x.MaDauSach == maDauSach && !x.DaXoa, cancellationToken))
            throw new NotFoundException("Không tìm thấy đầu sách.");

        return await db.BanSaos.AsNoTracking()
            .Where(x => x.MaDauSach == maDauSach)
            .OrderBy(x => x.MaCaBiet)
            .Select(BookMappings.BanSaoDtoExpr)
            .ToListAsync(cancellationToken);
    }

    public async Task<BanSaoDto> GetByCodeAsync(string maCaBiet, CancellationToken cancellationToken = default)
    {
        var code = maCaBiet.Trim().ToUpperInvariant();
        return await db.BanSaos.AsNoTracking()
                   .Where(x => x.MaCaBiet == code)
                   .Select(BookMappings.BanSaoDtoExpr)
                   .FirstOrDefaultAsync(cancellationToken)
               ?? throw new NotFoundException("Không tìm thấy bản sao với mã cá biệt này.");
    }

    public async Task<IReadOnlyList<BanSaoDto>> CreateAsync(int maDauSach, TaoBanSaoRequest request, CancellationToken cancellationToken = default)
    {
        var tenSach = await db.DauSachs.AsNoTracking()
            .Where(x => x.MaDauSach == maDauSach && !x.DaXoa)
            .Select(x => x.TenSach)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy đầu sách.");

        var ngayNhap = request.NgayNhap ?? clock.Today;
        var viTri = request.ViTriKe.Gon();

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        // Đọc mã lớn nhất bên trong giao tác. Hai request đồng thời có thể sinh trùng mã: unique index trên MaCaBiet
        // sẽ chặn bản ghi thứ hai (→ 409), người dùng chỉ cần thử lại.
        var maLonNhat = await db.BanSaos
            .Where(x => x.MaCaBiet.StartsWith(MaCaBiet.Prefix) && x.MaCaBiet.Length == 8)
            .OrderByDescending(x => x.MaCaBiet)
            .Select(x => x.MaCaBiet)
            .FirstOrDefaultAsync(cancellationToken);
        var so = MaCaBiet.SoLonNhat(maLonNhat);

        if (so + request.SoLuong > MaCaBiet.MaxSo)
            throw new BusinessRuleException("Đã hết dải mã cá biệt (CB000001–CB999999).");

        var moi = new List<BanSao>(request.SoLuong);
        for (var i = 0; i < request.SoLuong; i++)
        {
            moi.Add(new BanSao
            {
                MaCaBiet = MaCaBiet.Format(++so),
                MaDauSach = maDauSach,
                ViTriKe = viTri,
                TrangThai = TrangThaiBanSao.SanSang,
                NgayNhap = ngayNhap,
            });
        }

        db.BanSaos.AddRange(moi);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return moi.Select(x => new BanSaoDto(x.MaBanSao, x.MaCaBiet, x.MaDauSach, tenSach, x.ViTriKe, x.TrangThai, x.NgayNhap, x.GhiChu)).ToList();
    }

    public async Task<BanSaoDto> UpdateAsync(int maBanSao, CapNhatBanSaoRequest request, CancellationToken cancellationToken = default)
    {
        var copy = await db.BanSaos.FirstOrDefaultAsync(x => x.MaBanSao == maBanSao, cancellationToken)
                   ?? throw new NotFoundException("Không tìm thấy bản sao.");

        if (request.TrangThai != copy.TrangThai)
        {
            if (copy.TrangThai is TrangThaiBanSao.DangMuon or TrangThaiBanSao.DangGiu)
                throw new BusinessRuleException("Bản sao đang được mượn hoặc đang giữ, không thể đổi trạng thái.");
            if (!TrangThaiChoPhepDoi.Contains(request.TrangThai))
                throw new BusinessRuleException("Chỉ được đổi trạng thái sang Sẵn sàng, Hư hỏng, Thanh lý hoặc Mất.");

            copy.TrangThai = request.TrangThai;
        }

        copy.ViTriKe = request.ViTriKe.Gon();
        copy.GhiChu = request.GhiChu.Gon();
        await db.SaveChangesAsync(cancellationToken); // RowVersion lệch → DbUpdateConcurrencyException → 409

        return await db.BanSaos.AsNoTracking().Where(x => x.MaBanSao == maBanSao).Select(BookMappings.BanSaoDtoExpr).FirstAsync(cancellationToken);
    }
}

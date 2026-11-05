using Library.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Library.Application.Abstractions;

/// <summary>Cổng truy cập CSDL cho service (thay cho Repository pattern).</summary>
public interface IAppDbContext
{
    DbSet<TacGia> TacGias { get; }
    DbSet<TheLoai> TheLoais { get; }
    DbSet<NhaXuatBan> NhaXuatBans { get; }
    DbSet<DauSach> DauSachs { get; }
    DbSet<DauSachTacGia> DauSachTacGias { get; }
    DbSet<BanSao> BanSaos { get; }
    DbSet<NguoiDung> NguoiDungs { get; }
    DbSet<VaiTro> VaiTros { get; }
    DbSet<IdentityUserRole<int>> UserRoles { get; }
    DbSet<BanDoc> BanDocs { get; }
    DbSet<TheThuVien> TheThuViens { get; }
    DbSet<PhieuMuon> PhieuMuons { get; }
    DbSet<ChiTietPhieuMuon> ChiTietPhieuMuons { get; }
    DbSet<GiaHan> GiaHans { get; }
    DbSet<YeuCauMuon> YeuCauMuons { get; }
    DbSet<DatTruoc> DatTruocs { get; }
    DbSet<KhoanPhi> KhoanPhis { get; }
    DbSet<CauHinh> CauHinhs { get; }
    DbSet<DotKiemKe> DotKiemKes { get; }
    DbSet<ChiTietKiemKe> ChiTietKiemKes { get; }
    DbSet<ThongBao> ThongBaos { get; }
    DbSet<NhatKy> NhatKys { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}

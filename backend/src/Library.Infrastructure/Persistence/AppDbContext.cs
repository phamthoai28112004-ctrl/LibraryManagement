using Library.Application.Abstractions;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Library.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<NguoiDung, VaiTro, int>(options), IAppDbContext
{
    public DbSet<TacGia> TacGias => Set<TacGia>();
    public DbSet<TheLoai> TheLoais => Set<TheLoai>();
    public DbSet<NhaXuatBan> NhaXuatBans => Set<NhaXuatBan>();
    public DbSet<DauSach> DauSachs => Set<DauSach>();
    public DbSet<DauSachTacGia> DauSachTacGias => Set<DauSachTacGia>();
    public DbSet<BanSao> BanSaos => Set<BanSao>();
    public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
    public DbSet<VaiTro> VaiTros => Set<VaiTro>();
    public DbSet<BanDoc> BanDocs => Set<BanDoc>();
    public DbSet<TheThuVien> TheThuViens => Set<TheThuVien>();
    public DbSet<PhieuMuon> PhieuMuons => Set<PhieuMuon>();
    public DbSet<ChiTietPhieuMuon> ChiTietPhieuMuons => Set<ChiTietPhieuMuon>();
    public DbSet<GiaHan> GiaHans => Set<GiaHan>();
    public DbSet<YeuCauMuon> YeuCauMuons => Set<YeuCauMuon>();
    public DbSet<DatTruoc> DatTruocs => Set<DatTruoc>();
    public DbSet<KhoanPhi> KhoanPhis => Set<KhoanPhi>();
    public DbSet<CauHinh> CauHinhs => Set<CauHinh>();
    public DbSet<DotKiemKe> DotKiemKes => Set<DotKiemKe>();
    public DbSet<ChiTietKiemKe> ChiTietKiemKes => Set<ChiTietKiemKe>();
    public DbSet<ThongBao> ThongBaos => Set<ThongBao>();
    public DbSet<NhatKy> NhatKys => Set<NhatKy>();

    public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
        => Database.BeginTransactionAsync(cancellationToken);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Đổi tên các bảng Identity phụ (NguoiDung, VaiTro đặt trong configuration riêng).
        builder.Entity<IdentityUserRole<int>>().ToTable("NguoiDung_VaiTro");
        builder.Entity<IdentityUserClaim<int>>().ToTable("NguoiDung_Claims");
        builder.Entity<IdentityUserLogin<int>>().ToTable("NguoiDung_Logins");
        builder.Entity<IdentityUserToken<int>>().ToTable("NguoiDung_Tokens");
        builder.Entity<IdentityRoleClaim<int>>().ToTable("NguoiDung_VaiTroClaims");

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}

using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class ChiTietPhieuMuonConfiguration : IEntityTypeConfiguration<ChiTietPhieuMuon>
{
    public void Configure(EntityTypeBuilder<ChiTietPhieuMuon> builder)
    {
        builder.ToTable("ChiTietPhieuMuon");
        builder.HasKey(x => x.MaChiTiet);
        builder.Property(x => x.SoLanGiaHan).HasDefaultValue((byte)0).ValueGeneratedNever();

        // Một bản sao chỉ nằm trong tối đa một dòng đang mượn/quá hạn (chặn mượn trùng khi tranh chấp).
        builder.HasIndex(x => x.MaBanSao).IsUnique().HasFilter("[TrangThai] IN (0, 1)");
        builder.HasIndex(x => new { x.TrangThai, x.HanTra });

        builder.HasOne(x => x.PhieuMuon).WithMany(x => x.ChiTiets).HasForeignKey(x => x.MaPhieuMuon).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.BanSao).WithMany().HasForeignKey(x => x.MaBanSao).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ThuThuNhan).WithMany().HasForeignKey(x => x.MaThuThuNhan).OnDelete(DeleteBehavior.Restrict);
    }
}


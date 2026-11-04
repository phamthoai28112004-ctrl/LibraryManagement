using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class KhoanPhiConfiguration : IEntityTypeConfiguration<KhoanPhi>
{
    public void Configure(EntityTypeBuilder<KhoanPhi> builder)
    {
        builder.ToTable("KhoanPhi", t => t.HasCheckConstraint("CK_KhoanPhi_SoTien", "[SoTien] > 0"));
        builder.HasKey(x => x.MaKhoanPhi);
        builder.Property(x => x.SoTien).HasColumnType("decimal(12,0)");
        builder.Property(x => x.TrangThai).HasDefaultValue(Library.Domain.Enums.TrangThaiPhi.ChuaThanhToan).ValueGeneratedNever();
        builder.Property(x => x.GhiChu).HasMaxLength(300);

        builder.HasOne(x => x.BanDoc).WithMany().HasForeignKey(x => x.MaBanDoc).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ChiTiet).WithMany().HasForeignKey(x => x.MaChiTiet).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ThuThuThu).WithMany().HasForeignKey(x => x.MaThuThuThu).OnDelete(DeleteBehavior.Restrict);
    }
}


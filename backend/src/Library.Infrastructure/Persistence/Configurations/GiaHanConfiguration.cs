using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class GiaHanConfiguration : IEntityTypeConfiguration<GiaHan>
{
    public void Configure(EntityTypeBuilder<GiaHan> builder)
    {
        builder.ToTable("GiaHan", t => t.HasCheckConstraint("CK_GiaHan_HanTraMoi", "[HanTraMoi] > [HanTraCu]"));
        builder.HasKey(x => x.MaGiaHan);

        builder.HasOne(x => x.ChiTiet).WithMany(x => x.GiaHans).HasForeignKey(x => x.MaChiTiet).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.NguoiThucHien).WithMany().HasForeignKey(x => x.MaNguoiThucHien).OnDelete(DeleteBehavior.Restrict);
    }
}


using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class DotKiemKeConfiguration : IEntityTypeConfiguration<DotKiemKe>
{
    public void Configure(EntityTypeBuilder<DotKiemKe> builder)
    {
        builder.ToTable("DotKiemKe");
        builder.HasKey(x => x.MaDotKiemKe);
        builder.Property(x => x.TenDot).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PhamVi).HasMaxLength(200);

        builder.HasOne(x => x.NguoiTao).WithMany().HasForeignKey(x => x.MaNguoiTao).OnDelete(DeleteBehavior.Restrict);
    }
}


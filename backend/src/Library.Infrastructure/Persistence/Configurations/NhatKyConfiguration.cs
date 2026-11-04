using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class NhatKyConfiguration : IEntityTypeConfiguration<NhatKy>
{
    public void Configure(EntityTypeBuilder<NhatKy> builder)
    {
        builder.ToTable("NhatKy");
        builder.HasKey(x => x.MaNhatKy);
        builder.Property(x => x.HanhDong).HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(x => x.DoiTuong).HasMaxLength(50).IsUnicode(false).IsRequired();
        builder.Property(x => x.MaDoiTuong).HasMaxLength(50).IsUnicode(false);

        builder.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Restrict);
    }
}


using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class DauSachTacGiaConfiguration : IEntityTypeConfiguration<DauSachTacGia>
{
    public void Configure(EntityTypeBuilder<DauSachTacGia> builder)
    {
        builder.ToTable("DauSach_TacGia");
        builder.HasKey(x => new { x.MaDauSach, x.MaTacGia });
        builder.Property(x => x.ThuTu).HasDefaultValue((byte)1).ValueGeneratedNever();

        builder.HasOne(x => x.DauSach).WithMany(x => x.DauSachTacGias).HasForeignKey(x => x.MaDauSach).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.TacGia).WithMany(x => x.DauSachTacGias).HasForeignKey(x => x.MaTacGia).OnDelete(DeleteBehavior.Restrict);
    }
}


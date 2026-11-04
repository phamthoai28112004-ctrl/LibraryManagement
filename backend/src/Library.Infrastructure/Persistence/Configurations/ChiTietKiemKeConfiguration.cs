using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class ChiTietKiemKeConfiguration : IEntityTypeConfiguration<ChiTietKiemKe>
{
    public void Configure(EntityTypeBuilder<ChiTietKiemKe> builder)
    {
        builder.ToTable("ChiTietKiemKe");
        builder.HasKey(x => new { x.MaDotKiemKe, x.MaBanSao });
        builder.Property(x => x.GhiChu).HasMaxLength(300);

        builder.HasOne(x => x.DotKiemKe).WithMany(x => x.ChiTiets).HasForeignKey(x => x.MaDotKiemKe).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.BanSao).WithMany().HasForeignKey(x => x.MaBanSao).OnDelete(DeleteBehavior.Restrict);
    }
}


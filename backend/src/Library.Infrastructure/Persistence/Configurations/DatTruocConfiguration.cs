using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class DatTruocConfiguration : IEntityTypeConfiguration<DatTruoc>
{
    public void Configure(EntityTypeBuilder<DatTruoc> builder)
    {
        builder.ToTable("DatTruoc");
        builder.HasKey(x => x.MaDatTruoc);

        builder.HasIndex(x => new { x.MaDauSach, x.TrangThai, x.NgayDat });

        builder.HasOne(x => x.BanDoc).WithMany().HasForeignKey(x => x.MaBanDoc).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DauSach).WithMany(x => x.DatTruocs).HasForeignKey(x => x.MaDauSach).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.BanSaoGiu).WithMany().HasForeignKey(x => x.MaBanSaoGiu).OnDelete(DeleteBehavior.Restrict);
    }
}


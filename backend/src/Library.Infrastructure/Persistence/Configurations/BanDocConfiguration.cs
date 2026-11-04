using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class BanDocConfiguration : IEntityTypeConfiguration<BanDoc>
{
    public void Configure(EntityTypeBuilder<BanDoc> builder)
    {
        builder.ToTable("BanDoc");
        builder.HasKey(x => x.MaBanDoc);
        builder.Property(x => x.HoTen).HasMaxLength(150).IsRequired();
        builder.Property(x => x.SoGiayTo).HasMaxLength(20).IsUnicode(false).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(100).IsUnicode(false);
        builder.Property(x => x.SoDienThoai).HasMaxLength(15).IsUnicode(false);
        builder.Property(x => x.DiaChi).HasMaxLength(300);

        builder.HasIndex(x => x.SoGiayTo).IsUnique();
        builder.HasIndex(x => x.MaNguoiDung).IsUnique().HasFilter("[MaNguoiDung] IS NOT NULL");

        builder.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.MaNguoiDung).OnDelete(DeleteBehavior.Restrict);
    }
}


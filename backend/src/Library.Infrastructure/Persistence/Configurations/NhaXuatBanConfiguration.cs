using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class NhaXuatBanConfiguration : IEntityTypeConfiguration<NhaXuatBan>
{
    public void Configure(EntityTypeBuilder<NhaXuatBan> builder)
    {
        builder.ToTable("NhaXuatBan");
        builder.HasKey(x => x.MaNXB);
        builder.Property(x => x.TenNXB).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DiaChi).HasMaxLength(300);
        builder.Property(x => x.SoDienThoai).HasMaxLength(15).IsUnicode(false);
        builder.Property(x => x.Email).HasMaxLength(100).IsUnicode(false);
        builder.HasIndex(x => x.TenNXB).IsUnique();
    }
}


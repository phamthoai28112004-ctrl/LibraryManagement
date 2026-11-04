using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class DauSachConfiguration : IEntityTypeConfiguration<DauSach>
{
    public void Configure(EntityTypeBuilder<DauSach> builder)
    {
        builder.ToTable("DauSach");
        builder.HasKey(x => x.MaDauSach);
        builder.Property(x => x.ISBN).HasMaxLength(17).IsUnicode(false);
        builder.Property(x => x.TenSach).HasMaxLength(300).IsRequired();
        builder.Property(x => x.NgonNgu).HasMaxLength(50);
        builder.Property(x => x.GiaBia).HasColumnType("decimal(12,0)");
        builder.Property(x => x.AnhBia).HasMaxLength(500).IsUnicode(false);
        builder.Property(x => x.DaXoa).HasDefaultValue(false).ValueGeneratedNever();

        builder.HasIndex(x => x.ISBN).IsUnique().HasFilter("[ISBN] IS NOT NULL");
        builder.HasIndex(x => x.TenSach);

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_DauSach_SoTrang", "[SoTrang] > 0");
            t.HasCheckConstraint("CK_DauSach_GiaBia", "[GiaBia] >= 0");
        });

        builder.HasOne(x => x.TheLoai).WithMany(x => x.DauSachs).HasForeignKey(x => x.MaTheLoai).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.NhaXuatBan).WithMany(x => x.DauSachs).HasForeignKey(x => x.MaNXB).OnDelete(DeleteBehavior.Restrict);
    }
}


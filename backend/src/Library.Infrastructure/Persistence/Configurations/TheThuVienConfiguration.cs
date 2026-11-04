using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class TheThuVienConfiguration : IEntityTypeConfiguration<TheThuVien>
{
    public void Configure(EntityTypeBuilder<TheThuVien> builder)
    {
        builder.ToTable("TheThuVien", t => t.HasCheckConstraint("CK_TheThuVien_NgayHetHan", "[NgayHetHan] > [NgayCap]"));
        builder.HasKey(x => x.MaThe);
        builder.Property(x => x.SoThe).HasMaxLength(20).IsUnicode(false).IsRequired();
        builder.Property(x => x.LyDoKhoa).HasMaxLength(300);

        builder.HasIndex(x => x.SoThe).IsUnique();
        // Mỗi bạn đọc chỉ có một thẻ chưa bị thay thế (TrangThai <> DaThayThe).
        builder.HasIndex(x => x.MaBanDoc).IsUnique().HasFilter("[TrangThai] <> 2");

        builder.HasOne(x => x.BanDoc).WithMany(x => x.TheThuViens).HasForeignKey(x => x.MaBanDoc).OnDelete(DeleteBehavior.Restrict);
    }
}


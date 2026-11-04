using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class BanSaoConfiguration : IEntityTypeConfiguration<BanSao>
{
    public void Configure(EntityTypeBuilder<BanSao> builder)
    {
        builder.ToTable("BanSao", t => t.HasCheckConstraint("CK_BanSao_TrangThai", "[TrangThai] BETWEEN 0 AND 5"));
        builder.HasKey(x => x.MaBanSao);
        builder.Property(x => x.MaCaBiet).HasMaxLength(30).IsUnicode(false).IsRequired();
        builder.Property(x => x.ViTriKe).HasMaxLength(50);
        builder.Property(x => x.GhiChu).HasMaxLength(300);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => x.MaCaBiet).IsUnique();
        builder.HasIndex(x => new { x.MaDauSach, x.TrangThai });

        builder.HasOne(x => x.DauSach).WithMany(x => x.BanSaos).HasForeignKey(x => x.MaDauSach).OnDelete(DeleteBehavior.Restrict);
    }
}


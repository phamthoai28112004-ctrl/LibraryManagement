using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class PhieuMuonConfiguration : IEntityTypeConfiguration<PhieuMuon>
{
    public void Configure(EntityTypeBuilder<PhieuMuon> builder)
    {
        builder.ToTable("PhieuMuon");
        builder.HasKey(x => x.MaPhieuMuon);
        builder.Property(x => x.GhiChu).HasMaxLength(300);

        builder.HasOne(x => x.TheThuVien).WithMany().HasForeignKey(x => x.MaThe).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ThuThu).WithMany().HasForeignKey(x => x.MaThuThu).OnDelete(DeleteBehavior.Restrict);
    }
}


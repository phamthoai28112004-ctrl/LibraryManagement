using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class YeuCauMuonConfiguration : IEntityTypeConfiguration<YeuCauMuon>
{
    public void Configure(EntityTypeBuilder<YeuCauMuon> builder)
    {
        builder.ToTable("YeuCauMuon");
        builder.HasKey(x => x.MaYeuCau);

        builder.HasOne(x => x.BanDoc).WithMany().HasForeignKey(x => x.MaBanDoc).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.BanSao).WithMany().HasForeignKey(x => x.MaBanSao).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PhieuMuon).WithMany().HasForeignKey(x => x.MaPhieuMuon).OnDelete(DeleteBehavior.Restrict);
    }
}


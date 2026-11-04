using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class TacGiaConfiguration : IEntityTypeConfiguration<TacGia>
{
    public void Configure(EntityTypeBuilder<TacGia> builder)
    {
        builder.ToTable("TacGia");
        builder.HasKey(x => x.MaTacGia);
        builder.Property(x => x.TenTacGia).HasMaxLength(150).IsRequired();
        builder.Property(x => x.QuocTich).HasMaxLength(100);
    }
}


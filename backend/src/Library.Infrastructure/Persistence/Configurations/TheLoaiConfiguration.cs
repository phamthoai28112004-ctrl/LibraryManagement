using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class TheLoaiConfiguration : IEntityTypeConfiguration<TheLoai>
{
    public void Configure(EntityTypeBuilder<TheLoai> builder)
    {
        builder.ToTable("TheLoai");
        builder.HasKey(x => x.MaTheLoai);
        builder.Property(x => x.TenTheLoai).HasMaxLength(100).IsRequired();
        builder.Property(x => x.MoTa).HasMaxLength(500);
        builder.HasIndex(x => x.TenTheLoai).IsUnique();
    }
}


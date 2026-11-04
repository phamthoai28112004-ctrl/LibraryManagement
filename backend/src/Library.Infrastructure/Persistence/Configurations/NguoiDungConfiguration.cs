using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class NguoiDungConfiguration : IEntityTypeConfiguration<NguoiDung>
{
    public void Configure(EntityTypeBuilder<NguoiDung> builder)
    {
        builder.ToTable("NguoiDung");
        builder.Property(x => x.HoTen).HasMaxLength(150).IsRequired();
        builder.Property(x => x.AnhDaiDien).HasMaxLength(500).IsUnicode(false);
        builder.Property(x => x.PhoneNumber).HasMaxLength(15).IsUnicode(false);
        builder.Property(x => x.Email).IsRequired();
        builder.Property(x => x.HoatDong).HasDefaultValue(true).ValueGeneratedNever();

        // Identity mặc định không bắt email duy nhất ở mức CSDL.
        builder.HasIndex(x => x.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
    }
}


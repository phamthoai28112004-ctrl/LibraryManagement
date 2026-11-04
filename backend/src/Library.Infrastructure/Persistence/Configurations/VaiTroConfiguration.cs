using Library.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Library.Infrastructure.Persistence.Configurations;

public class VaiTroConfiguration : IEntityTypeConfiguration<VaiTro>
{
    public void Configure(EntityTypeBuilder<VaiTro> builder)
    {
        builder.ToTable("VaiTro");

        builder.HasData(
            new VaiTro { Id = 1, Name = "Admin", NormalizedName = "ADMIN", ConcurrencyStamp = "6b0c1f5e-8d0a-4a53-9a0e-0000000000a1" },
            new VaiTro { Id = 2, Name = "ThuThu", NormalizedName = "THUTHU", ConcurrencyStamp = "6b0c1f5e-8d0a-4a53-9a0e-0000000000a2" },
            new VaiTro { Id = 3, Name = "BanDoc", NormalizedName = "BANDOC", ConcurrencyStamp = "6b0c1f5e-8d0a-4a53-9a0e-0000000000a3" });
    }
}


using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Readers;

public class ReaderSeedTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact]
    public async Task Seed_6TaiKhoanBanDocVa30BanDocKhongTaiKhoan_MoiNguoiDungMotTheHienTai()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(36, await db.BanDocs.CountAsync());
        Assert.Equal(6, await db.BanDocs.CountAsync(x => x.MaNguoiDung != null));
        Assert.Equal(30, await db.BanDocs.CountAsync(x => x.MaNguoiDung == null));
        Assert.False(await db.BanDocs.AnyAsync(x => x.TheThuViens.Count(t => t.TrangThai != TrangThaiThe.DaThayThe) != 1));

        var soThe = await db.TheThuViens.Select(t => t.SoThe).ToListAsync();
        Assert.Equal(soThe.Count, soThe.Distinct().Count());
        Assert.All(soThe, s => Assert.Matches(@"^TV[0-9]{10}$", s));
    }

    [Fact]
    public async Task Seed_BandocTinhTrangTheDungSpec()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<NguoiDung>>();
        var homNay = scope.ServiceProvider.GetRequiredService<IClock>().Today;

        async Task<TheThuVien> TheCua(string tenDangNhap)
        {
            var user = (await users.FindByNameAsync(tenDangNhap))!;
            Assert.True(await users.IsInRoleAsync(user, Roles.BanDoc));
            Assert.True(await users.CheckPasswordAsync(user, "BanDoc@123"));
            var banDoc = await db.BanDocs.SingleAsync(x => x.MaNguoiDung == user.Id);
            return await db.TheThuViens.SingleAsync(t => t.MaBanDoc == banDoc.MaBanDoc && t.TrangThai != TrangThaiThe.DaThayThe);
        }

        foreach (var ten in new[] { "bandoc1", "bandoc2", "bandoc3", "bandoc4" })
        {
            var the = await TheCua(ten);
            Assert.Equal(TrangThaiThe.HoatDong, the.TrangThai);
            Assert.True(the.NgayHetHan >= homNay, $"{ten} phải còn hạn");
        }

        var hetHan = await TheCua("bandoc5");
        Assert.True(hetHan.NgayHetHan < homNay);
        Assert.Equal(TrangThaiThe.HoatDong, hetHan.TrangThai);

        var biKhoa = await TheCua("bandoc6");
        Assert.Equal(TrangThaiThe.BiKhoa, biKhoa.TrangThai);
        Assert.False(string.IsNullOrWhiteSpace(biKhoa.LyDoKhoa));
    }

    [Fact]
    public async Task Seed_ChayLaiKhongNhanDoi()
    {
        await _host.SeedAsync();
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(36, await db.BanDocs.CountAsync());
        Assert.Equal(36, await db.TheThuViens.CountAsync());
        Assert.Equal(1, await db.NguoiDungs.CountAsync(x => x.UserName == "bandoc1"));
    }

    [Fact]
    public async Task Seed_ThongTinBanDocHopLe()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var readers = await db.BanDocs.ToListAsync();

        Assert.Equal(readers.Count, readers.Select(r => r.SoGiayTo).Distinct().Count());
        Assert.All(readers, r =>
        {
            Assert.False(string.IsNullOrWhiteSpace(r.HoTen));
            Assert.NotNull(r.NgaySinh);
            Assert.Matches(@"^0[0-9]{9}$", r.SoDienThoai!);
        });
        Assert.Equal(readers.Count, readers.Select(r => r.HoTen).Distinct().Count());
    }
}

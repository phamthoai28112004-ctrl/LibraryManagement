using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Admin.Dtos;
using Library.Application.Features.Auth;
using Library.Application.Features.Auth.Dtos;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Library.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Auth;

public class UserServiceTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<int> IdAsync(AsyncServiceScope scope, string ten)
        => (await scope.ServiceProvider.GetRequiredService<UserManager<NguoiDung>>().FindByNameAsync(ten))!.Id;

    [Fact]
    public async Task List_TraVaiTroTungNguoiVaLocDuocTheoVaiTro()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();

        var all = await service.ListAsync(new UserListQuery());
        var thuThu = await service.ListAsync(new UserListQuery { Role = Roles.ThuThu });

        Assert.Equal(2, all.TotalItems);
        Assert.Equal([Roles.Admin], all.Items.Single(x => x.TenDangNhap == "admin").Roles);
        Assert.Equal("thuthu", Assert.Single(thuThu.Items).TenDangNhap);
    }

    [Fact]
    public async Task CreateThuThu_TaoTaiKhoanVaGhiNhatKy()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _host.CurrentUser.DangNhap(await IdAsync(scope, "admin"), Roles.Admin);

        var dto = await service.CreateThuThuAsync(new CreateUserRequest("thuthu2", "thuthu2@library.local", "Thủ thư 2", "ThuThu@123"));

        Assert.Equal([Roles.ThuThu], dto.Roles);
        Assert.True(await db.NhatKys.AnyAsync(x => x.HanhDong == "TaoTaiKhoan" && x.MaDoiTuong == dto.MaNguoiDung.ToString()));
    }

    [Fact]
    public async Task Lock_TuKhoaChinhMinh_BiTuChoi()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        var adminId = await IdAsync(scope, "admin");
        _host.CurrentUser.DangNhap(adminId, Roles.Admin);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.LockAsync(adminId));
    }

    [Fact]
    public async Task Lock_RoiUnlock_NguoiDungKhongDangNhapDuocRoiDangNhapLai()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        _host.CurrentUser.DangNhap(await IdAsync(scope, "admin"), Roles.Admin);
        var thuThuId = await IdAsync(scope, "thuthu");

        await service.LockAsync(thuThuId);
        await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(new LoginRequest("thuthu", "ThuThu@123")));

        await service.UnlockAsync(thuThuId);
        var result = await auth.LoginAsync(new LoginRequest("thuthu", "ThuThu@123"));
        Assert.Equal(thuThuId, result.User.MaNguoiDung);
    }

    [Fact]
    public async Task UpdateRoles_TuBoQuyenAdminCuaMinh_BiTuChoi()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        var adminId = await IdAsync(scope, "admin");
        _host.CurrentUser.DangNhap(adminId, Roles.Admin);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateRolesAsync(adminId, new UpdateRolesRequest([Roles.ThuThu])));
    }

    [Fact]
    public async Task UpdateRoles_DoiVaiTroNguoiKhac_ThanhCong()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        _host.CurrentUser.DangNhap(await IdAsync(scope, "admin"), Roles.Admin);
        var thuThuId = await IdAsync(scope, "thuthu");

        var dto = await service.UpdateRolesAsync(thuThuId, new UpdateRolesRequest([Roles.Admin, Roles.ThuThu]));

        Assert.Equal([Roles.Admin, Roles.ThuThu], dto.Roles);
    }

    [Fact]
    public async Task ResetPassword_DatMatKhauMoiVaXoaKhoaDangNhapSai()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IUserService>();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        _host.CurrentUser.DangNhap(await IdAsync(scope, "admin"), Roles.Admin);

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(new LoginRequest("thuthu", "Sai@12345")));

        await service.ResetPasswordAsync(await IdAsync(scope, "thuthu"), new ResetUserPasswordRequest("MatKhauMoi@1"));

        var result = await auth.LoginAsync(new LoginRequest("thuthu", "MatKhauMoi@1"));
        Assert.Equal("thuthu", (await scope.ServiceProvider.GetRequiredService<UserManager<NguoiDung>>().FindByIdAsync(result.User.MaNguoiDung.ToString()))!.UserName);
    }
}

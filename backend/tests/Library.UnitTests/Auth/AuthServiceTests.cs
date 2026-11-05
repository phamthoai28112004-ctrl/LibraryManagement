using System.Text.RegularExpressions;
using Library.Application.Common;
using Library.Application.Features.Auth;
using Library.Application.Features.Auth.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Auth;

public class AuthServiceTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private static RegisterRequest DangKy(string ten = "bandoc01", string email = "bandoc01@example.com", string soGiayTo = "012345678901")
        => new(ten, email, "BanDoc@123", "Nguyễn Văn A", soGiayTo, LoaiBanDoc.SinhVien);

    [Fact]
    public async Task Login_DungMatKhau_TraTokenVaVaiTro()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var result = await auth.LoginAsync(new LoginRequest("admin", "Admin@123"));

        Assert.False(string.IsNullOrEmpty(result.Token));
        Assert.Contains(Roles.Admin, result.User.Roles);
        Assert.True(result.ExpiresAt > DateTime.UtcNow.AddHours(7));
    }

    [Fact]
    public async Task Login_BangEmail_ThanhCong()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var result = await auth.LoginAsync(new LoginRequest("thuthu@library.local", "ThuThu@123"));

        Assert.Equal("thuthu@library.local", result.User.Email);
    }

    [Fact]
    public async Task Login_SaiMatKhauHoacKhongTonTai_CungMotThongBaoChung()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var saiMatKhau = await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(new LoginRequest("admin", "Sai@12345")));
        var khongTonTai = await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(new LoginRequest("khongco", "Sai@12345")));

        Assert.Equal("Tên đăng nhập hoặc mật khẩu không đúng", saiMatKhau.Message);
        Assert.Equal(saiMatKhau.Message, khongTonTai.Message);
    }

    [Fact]
    public async Task Login_Sai5Lan_BiKhoaKeCaKhiNhapDung()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        for (var i = 0; i < 5; i++)
            await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(new LoginRequest("thuthu", "Sai@12345")));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(new LoginRequest("thuthu", "ThuThu@123")));
        Assert.Contains("bị khóa", ex.Message);
    }

    [Fact]
    public async Task Login_TaiKhoanBiVoHieuHoa_BiTuChoi()
    {
        await _host.SeedNenAsync();
        await using (var scope = _host.NewScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<NguoiDung>>();
            var user = (await users.FindByNameAsync("thuthu"))!;
            user.HoatDong = false;
            await users.UpdateAsync(user);
        }

        await using var scope2 = _host.NewScope();
        var auth = scope2.ServiceProvider.GetRequiredService<IAuthService>();
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => auth.LoginAsync(new LoginRequest("thuthu", "ThuThu@123")));
        Assert.Contains("vô hiệu hóa", ex.Message);
    }

    [Fact]
    public async Task Register_TaoNguoiDungBanDocVaBanDocMoi()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var info = await auth.RegisterAsync(DangKy());

        Assert.Equal([Roles.BanDoc], info.Roles);
        var banDoc = await db.BanDocs.SingleAsync();
        Assert.Equal(info.MaNguoiDung, banDoc.MaNguoiDung);
        Assert.Equal("012345678901", banDoc.SoGiayTo);
        Assert.Equal(LoaiBanDoc.SinhVien, banDoc.LoaiBanDoc);
    }

    [Fact]
    public async Task Register_CungSoGiayToChuaCoTaiKhoan_LienKetBanDocCu()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.BanDocs.Add(new BanDoc { HoTen = "Hồ sơ do thủ thư tạo", SoGiayTo = "012345678901", LoaiBanDoc = LoaiBanDoc.Khac, NgayTao = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var info = await auth.RegisterAsync(DangKy());

        var banDoc = await db.BanDocs.SingleAsync();
        Assert.Equal(info.MaNguoiDung, banDoc.MaNguoiDung);
        Assert.Equal("Hồ sơ do thủ thư tạo", banDoc.HoTen);
        Assert.Equal(LoaiBanDoc.Khac, banDoc.LoaiBanDoc);
    }

    [Fact]
    public async Task Register_SoGiayToDaCoTaiKhoan_BiTuChoiVaKhongTaoNguoiDung()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await auth.RegisterAsync(DangKy());

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => auth.RegisterAsync(DangKy("bandoc02", "bandoc02@example.com")));

        Assert.Contains(ex.Errors, e => e.Contains("Số giấy tờ"));
        Assert.Equal(1, await db.BanDocs.CountAsync());
        Assert.False(await db.NguoiDungs.AnyAsync(x => x.UserName == "bandoc02"));
    }

    [Fact]
    public async Task Register_TrungTenDangNhapHoacEmail_BiTuChoi()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            auth.RegisterAsync(DangKy("admin", "admin@library.local", "999999999999")));

        Assert.Contains("Tên đăng nhập đã được sử dụng.", ex.Errors);
        Assert.Contains("Email đã được sử dụng.", ex.Errors);
    }

    [Fact]
    public async Task ForgotPassword_EmailKhongTonTai_KhongLoiVaKhongGuiMail()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        await auth.ForgotPasswordAsync(new ForgotPasswordRequest("khongco@example.com"));

        Assert.Empty(_host.Emails.Sent);
    }

    [Fact]
    public async Task ForgotPassword_RoiResetPassword_DangNhapDuocBangMatKhauMoi()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        await auth.ForgotPasswordAsync(new ForgotPasswordRequest("thuthu@library.local"));

        var mail = Assert.Single(_host.Emails.Sent);
        Assert.Equal("thuthu@library.local", mail.To);
        var match = Regex.Match(System.Net.WebUtility.HtmlDecode(mail.Body), @"reset-password\?email=([^&]+)&token=([^""]+)""");
        Assert.True(match.Success);
        var email = Uri.UnescapeDataString(match.Groups[1].Value);
        var token = Uri.UnescapeDataString(match.Groups[2].Value);

        await auth.ResetPasswordAsync(new ResetPasswordRequest(email, token, "MatKhauMoi@1"));

        var result = await auth.LoginAsync(new LoginRequest("thuthu", "MatKhauMoi@1"));
        Assert.Contains(Roles.ThuThu, result.User.Roles);
    }

    [Fact]
    public async Task ResetPassword_TokenSai_BiTuChoi()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            auth.ResetPasswordAsync(new ResetPasswordRequest("thuthu@library.local", "token-sai", "MatKhauMoi@1")));

        Assert.Contains("không hợp lệ", ex.Message);
    }

    [Fact]
    public async Task ChangePassword_SaiMatKhauCu_BiTuChoi_DungThiDoiDuoc()
    {
        await _host.SeedNenAsync();
        await using var scope = _host.NewScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var admin = await scope.ServiceProvider.GetRequiredService<UserManager<NguoiDung>>().FindByNameAsync("admin");
        _host.CurrentUser.DangNhap(admin!.Id, Roles.Admin);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            auth.ChangePasswordAsync(new ChangePasswordRequest("Sai@12345", "MatKhauMoi@1")));
        Assert.Equal("Mật khẩu hiện tại không đúng.", ex.Message);

        await auth.ChangePasswordAsync(new ChangePasswordRequest("Admin@123", "MatKhauMoi@1"));
        var result = await auth.LoginAsync(new LoginRequest("admin", "MatKhauMoi@1"));
        Assert.Equal(admin.Id, result.User.MaNguoiDung);
    }
}

using System.Net;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Auth.Dtos;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Library.Application.Features.Auth;

public class AuthService(
    UserManager<NguoiDung> userManager,
    IAppDbContext db,
    ITokenService tokenService,
    IEmailSender emailSender,
    ICurrentUser currentUser,
    IClock clock,
    IOptions<FrontendOptions> frontend,
    ILogger<AuthService> logger) : IAuthService
{
    private const string LoiDangNhap = "Tên đăng nhập hoặc mật khẩu không đúng";
    private const string LoiLienKetReset = "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var tenDangNhap = request.TenDangNhap.Trim();
        var user = await userManager.FindByNameAsync(tenDangNhap)
                   ?? await userManager.FindByEmailAsync(tenDangNhap);
        if (user is null) throw new BusinessRuleException(LoiDangNhap);

        if (await userManager.IsLockedOutAsync(user))
            throw new BusinessRuleException("Tài khoản tạm thời bị khóa do đăng nhập sai nhiều lần. Vui lòng thử lại sau 15 phút.");

        if (!await userManager.CheckPasswordAsync(user, request.MatKhau))
        {
            // Đủ số lần sai (5) Identity tự đặt KhoaDen = bây giờ + 15 phút.
            await userManager.AccessFailedAsync(user);
            throw new BusinessRuleException(LoiDangNhap);
        }

        if (!user.HoatDong)
            throw new BusinessRuleException("Tài khoản đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên.");

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = (await userManager.GetRolesAsync(user)).ToList();
        var token = tokenService.CreateToken(user, roles);
        return new LoginResponse(token.Token, token.ExpiresAt, ToUserInfo(user, roles));
    }

    public async Task<UserInfoDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var tenDangNhap = request.TenDangNhap.Trim();
        var email = request.Email.Trim();
        var soGiayTo = request.SoGiayTo.Trim().ToUpperInvariant();

        var loi = new List<string>();
        if (await userManager.FindByNameAsync(tenDangNhap) is not null) loi.Add("Tên đăng nhập đã được sử dụng.");
        if (await userManager.FindByEmailAsync(email) is not null) loi.Add("Email đã được sử dụng.");

        var banDoc = await db.BanDocs.FirstOrDefaultAsync(x => x.SoGiayTo == soGiayTo, cancellationToken);
        if (banDoc?.MaNguoiDung is not null) loi.Add("Số giấy tờ này đã được liên kết với một tài khoản khác.");
        if (loi.Count > 0) throw new BusinessRuleException("Không thể đăng ký tài khoản.", loi);

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        var user = new NguoiDung
        {
            UserName = tenDangNhap,
            Email = email,
            HoTen = request.HoTen.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : request.SoDienThoai.Trim(),
            HoatDong = true,
            NgayTao = clock.UtcNow,
        };

        var created = await userManager.CreateAsync(user, request.MatKhau);
        if (!created.Succeeded)
            throw new BusinessRuleException("Không thể đăng ký tài khoản.", IdentityErrors.ToMessages(created.Errors));

        var addRole = await userManager.AddToRoleAsync(user, Roles.BanDoc);
        if (!addRole.Succeeded)
            throw new BusinessRuleException("Không thể đăng ký tài khoản.", IdentityErrors.ToMessages(addRole.Errors));

        if (banDoc is null)
        {
            db.BanDocs.Add(new BanDoc
            {
                MaNguoiDung = user.Id,
                HoTen = user.HoTen,
                NgaySinh = request.NgaySinh,
                LoaiBanDoc = request.LoaiBanDoc,
                SoGiayTo = soGiayTo,
                Email = email,
                SoDienThoai = user.PhoneNumber,
                NgayTao = clock.UtcNow,
            });
        }
        else
        {
            // Hồ sơ do thủ thư tạo trước: giữ dữ liệu của thư viện, chỉ bổ sung phần còn trống.
            banDoc.MaNguoiDung = user.Id;
            banDoc.Email ??= email;
            banDoc.SoDienThoai ??= user.PhoneNumber;
            banDoc.NgaySinh ??= request.NgaySinh;
        }

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ToUserInfo(user, [Roles.BanDoc]);
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var user = await userManager.FindByEmailAsync(request.Email.Trim());
            if (user is null || !user.HoatDong) return;

            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var link = $"{frontend.Value.BaseUrl.TrimEnd('/')}/reset-password"
                       + $"?email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";

            var body = $"<p>Xin chào {WebUtility.HtmlEncode(user.HoTen)},</p>"
                       + "<p>Bạn vừa yêu cầu đặt lại mật khẩu. Nhấn vào liên kết dưới đây (có hiệu lực trong 2 giờ):</p>"
                       + $"<p><a href=\"{WebUtility.HtmlEncode(link)}\">Đặt lại mật khẩu</a></p>"
                       + "<p>Nếu không phải bạn yêu cầu, hãy bỏ qua email này.</p>";
            await emailSender.SendAsync(user.Email!, "Đặt lại mật khẩu thư viện", body, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Không để lộ lỗi ra ngoài: API luôn trả 200 để không dò được email.
            logger.LogError(ex, "Gửi email đặt lại mật khẩu thất bại.");
        }
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null) throw new BusinessRuleException(LoiLienKetReset);

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.MatKhauMoi);
        if (!result.Succeeded)
        {
            var messages = IdentityErrors.ToMessages(result.Errors);
            throw new BusinessRuleException(messages.Count == 1 ? messages[0] : "Không thể đặt lại mật khẩu.", messages);
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Bạn chưa đăng nhập.");
        var user = await userManager.FindByIdAsync(userId.ToString())
                   ?? throw new NotFoundException("Không tìm thấy tài khoản.");

        var result = await userManager.ChangePasswordAsync(user, request.MatKhauCu, request.MatKhauMoi);
        if (!result.Succeeded)
        {
            var messages = IdentityErrors.ToMessages(result.Errors);
            throw new BusinessRuleException(messages.Count == 1 ? messages[0] : "Không thể đổi mật khẩu.", messages);
        }
    }

    private static UserInfoDto ToUserInfo(NguoiDung user, IReadOnlyList<string> roles)
        => new(user.Id, user.HoTen, user.Email!, roles);
}

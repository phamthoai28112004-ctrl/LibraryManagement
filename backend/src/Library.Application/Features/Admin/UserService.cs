using System.Text.Json;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin.Dtos;
using Library.Application.Features.Auth;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Admin;

public class UserService(
    UserManager<NguoiDung> userManager,
    IAppDbContext db,
    ICurrentUser currentUser,
    IClock clock) : IUserService
{
    public async Task<PagedResult<UserDto>> ListAsync(UserListQuery query, CancellationToken cancellationToken = default)
    {
        var users = db.NguoiDungs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Keyword))
        {
            var keyword = query.Keyword.Trim();
            users = users.Where(x => x.UserName!.Contains(keyword) || x.HoTen.Contains(keyword) || x.Email!.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var role = query.Role;
            users = users.Where(x => db.UserRoles.Any(ur => ur.UserId == x.Id
                && db.VaiTros.Any(v => v.Id == ur.RoleId && v.Name == role)));
        }

        var total = await users.CountAsync(cancellationToken);
        var rows = await users
            .OrderByDescending(x => x.NgayTao).ThenBy(x => x.Id)
            .Skip(query.Skip).Take(query.PageSize)
            .Select(x => new { x.Id, x.UserName, x.HoTen, x.Email, x.PhoneNumber, x.HoatDong, x.LockoutEnd, x.NgayTao })
            .ToListAsync(cancellationToken);

        var ids = rows.Select(x => x.Id).ToList();
        var roleRows = await db.UserRoles.AsNoTracking()
            .Where(ur => ids.Contains(ur.UserId))
            .Join(db.VaiTros, ur => ur.RoleId, v => v.Id, (ur, v) => new { ur.UserId, v.Name })
            .ToListAsync(cancellationToken);
        var rolesByUser = roleRows.ToLookup(x => x.UserId, x => x.Name!);

        var items = rows.Select(x => new UserDto(
            x.Id, x.UserName!, x.HoTen, x.Email!, x.PhoneNumber,
            rolesByUser[x.Id].Order().ToList(),
            x.HoatDong, KhoaDen(x.LockoutEnd), x.NgayTao)).ToList();

        return new PagedResult<UserDto> { Items = items, Page = query.Page, PageSize = query.PageSize, TotalItems = total };
    }

    public async Task<UserDto> CreateThuThuAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        var tenDangNhap = request.TenDangNhap.Trim();
        var email = request.Email.Trim();

        var loi = new List<string>();
        if (await userManager.FindByNameAsync(tenDangNhap) is not null) loi.Add("Tên đăng nhập đã được sử dụng.");
        if (await userManager.FindByEmailAsync(email) is not null) loi.Add("Email đã được sử dụng.");
        if (loi.Count > 0) throw new BusinessRuleException("Không thể tạo tài khoản.", loi);

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        var user = new NguoiDung
        {
            UserName = tenDangNhap,
            Email = email,
            HoTen = request.HoTen.Trim(),
            HoatDong = true,
            NgayTao = clock.UtcNow,
        };

        var created = await userManager.CreateAsync(user, request.MatKhau);
        if (!created.Succeeded)
            throw new BusinessRuleException("Không thể tạo tài khoản.", IdentityErrors.ToMessages(created.Errors));

        var addRole = await userManager.AddToRoleAsync(user, Roles.ThuThu);
        if (!addRole.Succeeded)
            throw new BusinessRuleException("Không thể tạo tài khoản.", IdentityErrors.ToMessages(addRole.Errors));

        GhiNhatKy("TaoTaiKhoan", user.Id, new { tenDangNhap, roles = new[] { Roles.ThuThu } });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ToDto(user, [Roles.ThuThu]);
    }

    public async Task<UserDto> UpdateRolesAsync(int id, UpdateRolesRequest request, CancellationToken cancellationToken = default)
    {
        var user = await TimAsync(id);
        var moi = request.Roles.Distinct().ToList();

        if (id == currentUser.UserId && !moi.Contains(Roles.Admin))
            throw new BusinessRuleException("Bạn không thể tự bỏ quyền Admin của chính mình.");

        var cu = (await userManager.GetRolesAsync(user)).ToList();
        var xoa = cu.Except(moi).ToList();
        var them = moi.Except(cu).ToList();
        if (xoa.Count == 0 && them.Count == 0) return ToDto(user, cu);

        await using var tx = await db.BeginTransactionAsync(cancellationToken);

        if (xoa.Count > 0) await Kiem(await userManager.RemoveFromRolesAsync(user, xoa));
        if (them.Count > 0) await Kiem(await userManager.AddToRolesAsync(user, them));

        GhiNhatKy("DoiVaiTro", id, new { cu, moi });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return ToDto(user, moi);

        static Task Kiem(IdentityResult result)
            => result.Succeeded
                ? Task.CompletedTask
                : throw new BusinessRuleException("Không thể cập nhật vai trò.", IdentityErrors.ToMessages(result.Errors));
    }

    public async Task LockAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id == currentUser.UserId)
            throw new BusinessRuleException("Bạn không thể tự khóa tài khoản của chính mình.");

        var user = await TimAsync(id);
        if (!user.HoatDong) return;

        user.HoatDong = false;
        GhiNhatKy("KhoaTaiKhoan", id, new { user.UserName });
        await LuuAsync(user);
    }

    public async Task UnlockAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await TimAsync(id);

        // Mở khóa cũng xóa trạng thái khóa do đăng nhập sai nhiều lần.
        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);

        if (user.HoatDong) return;

        user.HoatDong = true;
        GhiNhatKy("MoKhoaTaiKhoan", id, new { user.UserName });
        await LuuAsync(user);
    }

    public async Task ResetPasswordAsync(int id, ResetUserPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var user = await TimAsync(id);

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, request.MatKhauMoi);
        if (!result.Succeeded)
            throw new BusinessRuleException("Không thể đặt lại mật khẩu.", IdentityErrors.ToMessages(result.Errors));

        await userManager.SetLockoutEndDateAsync(user, null);
        await userManager.ResetAccessFailedCountAsync(user);

        GhiNhatKy("DatLaiMatKhau", id, new { user.UserName });
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<NguoiDung> TimAsync(int id)
        => await userManager.FindByIdAsync(id.ToString())
           ?? throw new NotFoundException("Không tìm thấy tài khoản.");

    /// <summary>Lưu thay đổi của user cùng NhatKy vừa thêm trong một lần SaveChanges.</summary>
    private async Task LuuAsync(NguoiDung user)
    {
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new BusinessRuleException("Không thể cập nhật tài khoản.", IdentityErrors.ToMessages(result.Errors));
    }

    private void GhiNhatKy(string hanhDong, int maDoiTuong, object chiTiet)
        => db.NhatKys.Add(new NhatKy
        {
            MaNguoiDung = currentUser.UserId,
            HanhDong = hanhDong,
            DoiTuong = "NguoiDung",
            MaDoiTuong = maDoiTuong.ToString(),
            ThoiGian = clock.UtcNow,
            ChiTiet = JsonSerializer.Serialize(chiTiet),
        });

    private DateTime? KhoaDen(DateTimeOffset? lockoutEnd)
        => lockoutEnd is { } end && end.UtcDateTime > clock.UtcNow ? end.UtcDateTime : null;

    private UserDto ToDto(NguoiDung u, IReadOnlyList<string> roles)
        => new(u.Id, u.UserName!, u.HoTen, u.Email!, u.PhoneNumber, roles.Order().ToList(),
            u.HoatDong, KhoaDen(u.LockoutEnd), u.NgayTao);
}

using Library.Application.Abstractions;
using Library.Application.Features.Auth.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Auth;

public class ProfileService(UserManager<NguoiDung> userManager, IAppDbContext db, ICurrentUser currentUser) : IProfileService
{
    public async Task<ProfileDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var user = await LayNguoiDungAsync();
        return await DungHoSoAsync(user, cancellationToken);
    }

    public async Task<ProfileDto> UpdateAsync(UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await LayNguoiDungAsync();
        var soDienThoai = string.IsNullOrWhiteSpace(request.SoDienThoai) ? null : request.SoDienThoai.Trim();

        user.HoTen = request.HoTen.Trim();
        user.PhoneNumber = soDienThoai;

        var banDoc = await db.BanDocs.FirstOrDefaultAsync(x => x.MaNguoiDung == user.Id, cancellationToken);
        if (banDoc is not null)
        {
            banDoc.HoTen = user.HoTen;
            banDoc.SoDienThoai = soDienThoai;
            banDoc.NgaySinh = request.NgaySinh;
            banDoc.GioiTinh = request.GioiTinh;
            banDoc.DiaChi = string.IsNullOrWhiteSpace(request.DiaChi) ? null : request.DiaChi.Trim();
        }

        // UpdateAsync lưu cả thay đổi BanDoc vì dùng chung DbContext.
        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
            throw new BusinessRuleException("Không thể cập nhật hồ sơ.", IdentityErrors.ToMessages(result.Errors));

        return await DungHoSoAsync(user, cancellationToken);
    }

    private async Task<NguoiDung> LayNguoiDungAsync()
    {
        var userId = currentUser.UserId ?? throw new ForbiddenException("Bạn chưa đăng nhập.");
        return await userManager.FindByIdAsync(userId.ToString())
               ?? throw new NotFoundException("Không tìm thấy tài khoản.");
    }

    private async Task<ProfileDto> DungHoSoAsync(NguoiDung user, CancellationToken cancellationToken)
    {
        var roles = (await userManager.GetRolesAsync(user)).ToList();

        var banDoc = await db.BanDocs.AsNoTracking()
            .Where(x => x.MaNguoiDung == user.Id)
            .Select(x => new BanDocInfoDto(x.MaBanDoc, x.HoTen, x.NgaySinh, x.GioiTinh, x.LoaiBanDoc, x.SoGiayTo, x.DiaChi))
            .FirstOrDefaultAsync(cancellationToken);

        TheInfoDto? the = null;
        if (banDoc is not null)
        {
            // Thẻ hiện tại = thẻ chưa bị thay thế (tối đa một thẻ theo unique index có lọc).
            the = await db.TheThuViens.AsNoTracking()
                .Where(x => x.MaBanDoc == banDoc.MaBanDoc && x.TrangThai != TrangThaiThe.DaThayThe)
                .Select(x => new TheInfoDto(x.MaThe, x.SoThe, x.NgayCap, x.NgayHetHan, x.TrangThai, x.LyDoKhoa))
                .FirstOrDefaultAsync(cancellationToken);
        }

        return new ProfileDto(user.Id, user.UserName!, user.HoTen, user.Email!, user.PhoneNumber,
            user.AnhDaiDien, roles, banDoc, the);
    }
}

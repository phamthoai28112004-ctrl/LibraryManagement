using Library.Application.Common;

namespace Library.Application.Features.Admin.Dtos;

public class UserListQuery : PagingQuery
{
    /// <summary>Tìm theo tên đăng nhập, họ tên hoặc email.</summary>
    public string? Keyword { get; set; }

    /// <summary>Lọc theo vai trò (Admin, ThuThu, BanDoc).</summary>
    public string? Role { get; set; }
}

public record UserDto(
    int MaNguoiDung,
    string TenDangNhap,
    string HoTen,
    string Email,
    string? SoDienThoai,
    IReadOnlyList<string> Roles,
    bool HoatDong,
    DateTime? KhoaDen,
    DateTime NgayTao);

/// <summary>Tạo tài khoản ThuThu.</summary>
public record CreateUserRequest(string TenDangNhap, string Email, string HoTen, string MatKhau);

public record UpdateRolesRequest(IReadOnlyList<string> Roles);

public record ResetUserPasswordRequest(string MatKhauMoi);

/// <summary>Body PUT /api/settings; mọi trường bắt buộc để tránh vô tình đặt lại về mặc định.</summary>
public record CapNhatQuyDinhRequest(
    int? SoThangHieuLucThe,
    int? SoCuonToiDa,
    int? SoNgayMuon,
    int? SoLanGiaHanToiDa,
    int? SoNgayGiaHan,
    decimal? PhiTreHanMoiNgay,
    int? SoDatTruocToiDa,
    int? SoNgayGiuDatTruoc,
    int? SoNgayNhanYeuCauMuon);

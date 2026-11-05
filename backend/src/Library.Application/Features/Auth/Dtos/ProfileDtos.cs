using Library.Domain.Enums;

namespace Library.Application.Features.Auth.Dtos;

public record UpdateProfileRequest(
    string HoTen,
    string? SoDienThoai = null,
    DateOnly? NgaySinh = null,
    GioiTinh? GioiTinh = null,
    string? DiaChi = null);

public record BanDocInfoDto(
    int MaBanDoc,
    string HoTen,
    DateOnly? NgaySinh,
    GioiTinh? GioiTinh,
    LoaiBanDoc LoaiBanDoc,
    string SoGiayTo,
    string? DiaChi);

public record TheInfoDto(
    int MaThe,
    string SoThe,
    DateOnly NgayCap,
    DateOnly NgayHetHan,
    TrangThaiThe TrangThai,
    string? LyDoKhoa);

public record ProfileDto(
    int MaNguoiDung,
    string TenDangNhap,
    string HoTen,
    string Email,
    string? SoDienThoai,
    string? AnhDaiDien,
    IReadOnlyList<string> Roles,
    BanDocInfoDto? BanDoc,
    TheInfoDto? The);

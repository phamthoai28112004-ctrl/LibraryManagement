using Library.Application.Common;
using Library.Domain.Enums;

namespace Library.Application.Features.Readers.Dtos;

public class ReaderListQuery : PagingQuery
{
    /// <summary>Tìm theo họ tên, số giấy tờ hoặc số thẻ.</summary>
    public string? Keyword { get; set; }

    public LoaiBanDoc? LoaiBanDoc { get; set; }
}

public record TheThuVienDto(
    int MaThe,
    int MaBanDoc,
    string SoThe,
    DateOnly NgayCap,
    DateOnly NgayHetHan,
    TrangThaiThe TrangThai,
    string? LyDoKhoa);

public record ReaderListItemDto(
    int MaBanDoc,
    string HoTen,
    LoaiBanDoc LoaiBanDoc,
    string SoGiayTo,
    string? Email,
    string? SoDienThoai,
    bool CoTaiKhoan,
    TheThuVienDto? The);

public record SachDangMuonDto(int MaChiTiet, string MaCaBiet, string TenSach, DateOnly HanTra, TrangThaiChiTietMuon TrangThai);

public record PhiChuaTraDto(int MaKhoanPhi, LoaiPhi LoaiPhi, decimal SoTien, DateTime NgayLap);

/// <summary>Hồ sơ bạn đọc + thẻ hiện tại (chưa bị thay thế) + sách đang mượn/quá hạn + phí chưa trả.</summary>
public record ReaderDetailDto(
    int MaBanDoc,
    string HoTen,
    DateOnly? NgaySinh,
    GioiTinh? GioiTinh,
    LoaiBanDoc LoaiBanDoc,
    string SoGiayTo,
    string? Email,
    string? SoDienThoai,
    string? DiaChi,
    DateTime NgayTao,
    bool CoTaiKhoan,
    TheThuVienDto? The,
    IReadOnlyList<SachDangMuonDto> DangMuon,
    IReadOnlyList<PhiChuaTraDto> PhiChuaTra,
    decimal TongPhiChuaTra);

/// <summary>Body POST/PUT /api/readers.</summary>
public record LuuBanDocRequest(
    string HoTen,
    DateOnly? NgaySinh,
    GioiTinh? GioiTinh,
    LoaiBanDoc LoaiBanDoc,
    string SoGiayTo,
    string? Email,
    string? SoDienThoai,
    string? DiaChi);

/// <summary>Body PUT /api/cards/{id}/lock.</summary>
public record KhoaTheRequest(string LyDo);

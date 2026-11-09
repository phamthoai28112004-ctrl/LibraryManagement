using Library.Application.Common;
using Library.Application.Features.Readers.Dtos;
using Library.Domain.Enums;

namespace Library.Application.Features.Loans.Dtos;

public class LoanListQuery : PagingQuery
{
    public TrangThaiPhieuMuon? TrangThai { get; set; }
    public int? MaBanDoc { get; set; }

    /// <summary>Ngày mượn từ (ngày VN, bao gồm).</summary>
    public DateOnly? From { get; set; }

    /// <summary>Ngày mượn đến hết (ngày VN, bao gồm).</summary>
    public DateOnly? To { get; set; }

    /// <summary>true: chỉ phiếu đang có cuốn quá hạn; false: chỉ phiếu không có cuốn quá hạn.</summary>
    public bool? QuaHan { get; set; }
}

public record ChiTietMuonDto(
    int MaChiTiet,
    int MaBanSao,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    DateOnly HanTra,
    DateTime? NgayTra,
    byte SoLanGiaHan,
    TrangThaiChiTietMuon TrangThai,
    TinhTrangKhiTra? TinhTrangKhiTra);

public record PhieuMuonDto(
    int MaPhieuMuon,
    int MaThe,
    string SoThe,
    int MaBanDoc,
    string HoTenBanDoc,
    int MaThuThu,
    string TenThuThu,
    DateTime NgayMuon,
    NguonPhieuMuon Nguon,
    TrangThaiPhieuMuon TrangThai,
    string? GhiChu,
    IReadOnlyList<ChiTietMuonDto> ChiTiets);

public record SachDangMuonDto(
    int MaChiTiet,
    int MaPhieuMuon,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    string? AnhBia,
    DateTime NgayMuon,
    DateOnly HanTra,
    byte SoLanGiaHan,
    TrangThaiChiTietMuon TrangThai,
    int SoNgayTre,
    bool CoTheGiaHan,
    string? LyDoKhongGiaHan);

public record LichSuMuonDto(
    int MaChiTiet,
    int MaPhieuMuon,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    string? AnhBia,
    DateTime NgayMuon,
    DateOnly HanTra,
    DateTime? NgayTra,
    byte SoLanGiaHan,
    TrangThaiChiTietMuon TrangThai,
    TinhTrangKhiTra? TinhTrangKhiTra);

/// <summary>Kết quả đánh giá QD08: danh sách rỗng nghĩa là đủ điều kiện.</summary>
public record DanhGiaDieuKien(List<string> LyDo, int SoDangMuon);

public record BanDocTomTatDto(int MaBanDoc, string HoTen, LoaiBanDoc LoaiBanDoc, string SoGiayTo);

public record BanSaoDangGiuDto(int MaBanSao, string MaCaBiet, int MaDauSach, string TenSach, DateTime? HanGiu);

public record EligibilityDto(
    bool Eligible,
    IReadOnlyList<string> Reasons,
    BanDocTomTatDto BanDoc,
    TheThuVienDto The,
    int SoCuonDangMuon,
    int SoCuonConDuocMuon,
    IReadOnlyList<BanSaoDangGiuDto> BanSaoDangGiu,
    DateOnly HanTraDuKien);

public record TaoPhieuMuonRequest(string SoThe, IReadOnlyList<string> MaCaBiet, string? GhiChu);

public record TraSachRequest(string MaCaBiet, TinhTrangKhiTra TinhTrang, int? PhanTramBoiThuong);

public record ReturnPreviewDto(
    int MaChiTiet,
    int MaPhieuMuon,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    decimal GiaBia,
    BanDocTomTatDto BanDoc,
    string SoThe,
    DateTime NgayMuon,
    DateOnly HanTra,
    int SoNgayTre,
    decimal PhiTreHanDuKien);

public record KetQuaTraSachDto(
    int MaChiTiet,
    string MaCaBiet,
    string TenSach,
    int SoNgayTre,
    decimal PhiTreHan,
    decimal PhiHuHong,
    bool ChuyenChoDatTruoc,
    bool PhieuDaTraHet);

public record KetQuaGiaHanDto(int MaChiTiet, DateOnly HanTraMoi, byte SoLanGiaHan);

public record KetQuaBaoMatDto(
    int MaChiTiet,
    string MaCaBiet,
    string TenSach,
    int SoNgayTre,
    decimal PhiMatSach,
    decimal PhiTreHan,
    decimal TongPhi);

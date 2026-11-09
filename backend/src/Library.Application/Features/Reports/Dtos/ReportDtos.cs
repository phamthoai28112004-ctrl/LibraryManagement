using Library.Domain.Enums;

namespace Library.Application.Features.Reports.Dtos;

/// <summary>Khoảng ngày VN, bao gồm hai đầu. Bỏ trống: đến hôm nay, từ 30 ngày gần nhất.</summary>
public class ReportRangeQuery
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public class LoanReportQuery : ReportRangeQuery
{
    /// <summary><c>day</c> (mặc định) hoặc <c>month</c>.</summary>
    public string? GroupBy { get; set; }
}

public class TopBooksReportQuery : ReportRangeQuery
{
    public int Top { get; set; } = ReportDefaults.Top;
}

public class ReportExportQuery : ReportRangeQuery
{
    /// <summary><c>loans</c>, <c>top-books</c>, <c>overdue</c> hoặc <c>fees</c>.</summary>
    public string? Type { get; set; }
    public string? GroupBy { get; set; }
    public int Top { get; set; } = ReportDefaults.Top;
}

public static class ReportDefaults
{
    public const int Top = 10;
    public const int TopMax = 100;
}

/// <summary><c>Ky</c>: <c>yyyy-MM-dd</c> khi nhóm theo ngày, <c>yyyy-MM</c> khi nhóm theo tháng.</summary>
public record LuotMuonTheoKyDto(string Ky, int SoLuot);

public record BaoCaoSachMuonNhieuDto(int MaDauSach, string TenSach, string? ISBN, string TenTheLoai, int SoLuotMuon);

public record BaoCaoQuaHanDto(
    int MaChiTiet,
    int MaPhieuMuon,
    string MaCaBiet,
    int MaDauSach,
    string TenSach,
    int MaBanDoc,
    string HoTenBanDoc,
    string SoThe,
    string? SoDienThoai,
    DateTime NgayMuon,
    DateOnly HanTra,
    int SoNgayTre,
    decimal PhiTreHanDuKien);

public record BaoCaoPhiTheoLoaiDto(LoaiPhi LoaiPhi, decimal DaThu, decimal ChuaThu, decimal Mien);

public record BaoCaoPhiDto(IReadOnlyList<BaoCaoPhiTheoLoaiDto> TheoLoai, decimal TongDaThu, decimal TongChuaThu, decimal TongMien);

public record DashboardDto(
    int TongDauSach,
    int TongBanSao,
    int TongBanDoc,
    int SoPhieuDangMuon,
    int SoCuonQuaHan,
    decimal PhiChuaThu,
    IReadOnlyList<LuotMuonTheoKyDto> LuotMuon30Ngay);

public record FileExcelDto(byte[] NoiDung, string TenFile);

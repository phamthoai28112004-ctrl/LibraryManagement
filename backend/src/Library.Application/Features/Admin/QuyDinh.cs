namespace Library.Application.Features.Admin;

/// <summary>Các tham số nghiệp vụ QD01–QD10 đọc từ bảng CauHinh.</summary>
public record QuyDinh
{
    /// <summary>QD01</summary>
    public int SoThangHieuLucThe { get; init; } = 12;
    /// <summary>QD02</summary>
    public int SoCuonToiDa { get; init; } = 5;
    /// <summary>QD03</summary>
    public int SoNgayMuon { get; init; } = 14;
    /// <summary>QD04</summary>
    public int SoLanGiaHanToiDa { get; init; } = 1;
    /// <summary>QD04</summary>
    public int SoNgayGiaHan { get; init; } = 7;
    /// <summary>QD05</summary>
    public decimal PhiTreHanMoiNgay { get; init; } = 2000;
    /// <summary>QD09</summary>
    public int SoDatTruocToiDa { get; init; } = 3;
    /// <summary>QD09</summary>
    public int SoNgayGiuDatTruoc { get; init; } = 3;
    /// <summary>QD10</summary>
    public int SoNgayNhanYeuCauMuon { get; init; } = 2;
}

/// <summary>Khóa trong bảng CauHinh.</summary>
public static class CauHinhKeys
{
    public const string SoThangHieuLucThe = nameof(SoThangHieuLucThe);
    public const string SoCuonToiDa = nameof(SoCuonToiDa);
    public const string SoNgayMuon = nameof(SoNgayMuon);
    public const string SoLanGiaHanToiDa = nameof(SoLanGiaHanToiDa);
    public const string SoNgayGiaHan = nameof(SoNgayGiaHan);
    public const string PhiTreHanMoiNgay = nameof(PhiTreHanMoiNgay);
    public const string SoDatTruocToiDa = nameof(SoDatTruocToiDa);
    public const string SoNgayGiuDatTruoc = nameof(SoNgayGiuDatTruoc);
    public const string SoNgayNhanYeuCauMuon = nameof(SoNgayNhanYeuCauMuon);
    public const string NgayChayTacVuNen = nameof(NgayChayTacVuNen);
}

namespace Library.Application.Abstractions;

public record CotExcel(string TieuDe, double DoRong = 18);

/// <summary>Một bảng dữ liệu cần xuất. Ô nhận string, int, decimal, DateOnly hoặc null.</summary>
public record BangExcel(
    string TenSheet,
    string TieuDe,
    string? PhuDe,
    IReadOnlyList<CotExcel> Cots,
    IReadOnlyList<IReadOnlyList<object?>> Dongs);

/// <summary>Tách ClosedXML khỏi tầng Application.</summary>
public interface IExcelExporter
{
    byte[] Xuat(BangExcel bang);
}

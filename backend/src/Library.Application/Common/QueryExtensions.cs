namespace Library.Application.Common;

public static class QueryExtensions
{
    /// <summary>Cắt khoảng trắng; từ khóa rỗng coi như không lọc (trả null).</summary>
    public static string? ChuanHoaTuKhoa(this string? keyword) => keyword.Gon();

    /// <summary>Cắt khoảng trắng; chuỗi rỗng lưu thành null.</summary>
    public static string? Gon(this string? value)
    {
        var v = value?.Trim();
        return string.IsNullOrEmpty(v) ? null : v;
    }
}

namespace Library.Application.Features.Readers;

/// <summary>Số thẻ dạng "TV" + năm (4 chữ số) + số thứ tự 6 chữ số, đánh số lại từ 000001 mỗi năm (SPEC: TheThuVien.SoThe).</summary>
public static class ReaderCodes
{
    public const string Prefix = "TV";
    public const int Length = 12;
    public const int MaxSo = 999_999;

    public static string PrefixNam(int nam) => $"{Prefix}{nam:D4}";

    public static string Format(int nam, int so) => $"{PrefixNam(nam)}{so:D6}";

    /// <summary>Số thứ tự lớn nhất đã dùng trong năm, suy ra từ số thẻ lớn nhất của năm đó (độ dài cố định nên so sánh chuỗi = so sánh số).</summary>
    public static int SoLonNhat(string? soTheLonNhat, int nam)
        => soTheLonNhat is { Length: Length } s && s.StartsWith(PrefixNam(nam), StringComparison.Ordinal)
           && int.TryParse(s.AsSpan(6), out var so) ? so : 0;
}

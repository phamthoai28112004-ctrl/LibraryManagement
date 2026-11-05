namespace Library.Application.Features.Books;

/// <summary>Mã cá biệt dạng "CB" + 6 chữ số (SPEC: BanSao.MaCaBiet).</summary>
public static class MaCaBiet
{
    public const string Prefix = "CB";
    public const int MaxSo = 999_999;

    public static string Format(int so) => $"{Prefix}{so:D6}";

    /// <summary>Số thứ tự lớn nhất đã dùng, suy ra từ mã lớn nhất (chuỗi cố định độ dài nên so sánh chuỗi = so sánh số).</summary>
    public static int SoLonNhat(string? maLonNhat)
        => maLonNhat is { Length: 8 } && maLonNhat.StartsWith(Prefix, StringComparison.Ordinal)
           && int.TryParse(maLonNhat.AsSpan(2), out var so) ? so : 0;
}

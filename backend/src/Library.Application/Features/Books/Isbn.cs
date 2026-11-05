namespace Library.Application.Features.Books;

public static class Isbn
{
    /// <summary>Bỏ dấu gạch/khoảng trắng và đổi sang chữ hoa, để "978-0-13-235088-4" và "9780132350884" là cùng một ISBN (index unique).</summary>
    public static string? Chuan(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var chars = value.Where(c => c is not ('-' or ' ')).Select(char.ToUpperInvariant).ToArray();
        return chars.Length == 0 ? null : new string(chars);
    }

    /// <summary>Hình thức hợp lệ: ISBN-13 (13 chữ số) hoặc ISBN-10 (9 chữ số + chữ số/X). Không kiểm tra số kiểm tra.</summary>
    public static bool HopLe(string? value)
    {
        var s = Chuan(value);
        if (s is null) return true;
        return s.Length switch
        {
            13 => s.All(char.IsAsciiDigit),
            10 => s[..9].All(char.IsAsciiDigit) && (char.IsAsciiDigit(s[9]) || s[9] == 'X'),
            _ => false,
        };
    }
}

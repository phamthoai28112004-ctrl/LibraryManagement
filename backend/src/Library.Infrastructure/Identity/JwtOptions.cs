namespace Library.Infrastructure.Identity;

/// <summary>Cấu hình mục "Jwt". Key lấy từ user-secrets / biến môi trường.</summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "LibraryApi";
    public string Audience { get; set; } = "LibraryClient";
    public string Key { get; set; } = "";
    public int ExpiresHours { get; set; } = 8;
}

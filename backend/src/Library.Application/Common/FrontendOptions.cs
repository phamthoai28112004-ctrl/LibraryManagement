namespace Library.Application.Common;

/// <summary>Cấu hình mục "Frontend" trong appsettings (dùng dựng liên kết trong email).</summary>
public class FrontendOptions
{
    public const string SectionName = "Frontend";

    public string BaseUrl { get; set; } = "http://localhost:5173";
}

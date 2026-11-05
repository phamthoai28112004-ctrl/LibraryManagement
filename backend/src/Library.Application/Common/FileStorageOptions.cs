namespace Library.Application.Common;

/// <summary>Cấu hình mục "FileStorage" trong appsettings.</summary>
public class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    public int MaxCoverSizeMb { get; set; } = 2;
}

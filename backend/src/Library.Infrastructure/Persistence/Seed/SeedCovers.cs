using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.FileProviders;

namespace Library.Infrastructure.Persistence.Seed;

/// <summary>
/// Ảnh bìa của dữ liệu mẫu (<c>Persistence/Seed/covers/*.jpg</c>) được nhúng vào assembly và phục vụ tại
/// <see cref="RequestPath"/>. Không chép vào wwwroot/uploads nên bản dev và bản publish dùng chung database
/// vẫn đều thấy ảnh; khi thay bìa, <c>IFileStorage.DeleteAsync</c> bỏ qua đường dẫn này nên ảnh mẫu không bị xóa.
/// </summary>
public static class SeedCovers
{
    public const string RequestPath = "/seed-covers";

    /// <summary>Phải trùng thuộc tính <c>SeedCoversNamespace</c> trong Library.Infrastructure.csproj.</summary>
    internal const string ResourceNamespace = "seed.covers";

    private static readonly EmbeddedFileProvider Provider = new(typeof(SeedCovers).Assembly, ResourceNamespace);

    public static bool Exists(string fileName) => Provider.GetFileInfo(fileName).Exists;

    public static string UrlFor(string fileName) => $"{RequestPath}/{fileName}";

    public static IApplicationBuilder UseSeedCovers(this IApplicationBuilder app)
        => app.UseStaticFiles(new StaticFileOptions { FileProvider = Provider, RequestPath = RequestPath });
}

using Library.Application.Abstractions;
using Microsoft.AspNetCore.Hosting;

namespace Library.Infrastructure.Services;

/// <summary>Lưu tệp vào <c>{WebRoot}/uploads/{folder}/{guid}{ext}</c>; được phục vụ bởi UseStaticFiles tại <c>/uploads/...</c>.</summary>
public class LocalFileStorage(IWebHostEnvironment environment) : IFileStorage
{
    private const string UploadsSegment = "uploads";

    private string WebRoot => environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");

    private string UploadsRoot => Path.GetFullPath(Path.Combine(WebRoot, UploadsSegment));

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        // folder/extension do code gọi truyền vào nhưng vẫn chặn ký tự đường dẫn để không thể thoát khỏi thư mục uploads.
        if (folder.Any(c => c is '/' or '\\' or '.') || folder.Length == 0)
            throw new ArgumentException("Tên thư mục không hợp lệ.", nameof(folder));
        if (extension.Length < 2 || extension[0] != '.' || extension.Skip(1).Any(c => !char.IsAsciiLetterOrDigit(c)))
            throw new ArgumentException("Đuôi tệp không hợp lệ.", nameof(extension));

        var directory = Path.Combine(UploadsRoot, folder);
        Directory.CreateDirectory(directory);

        var fileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        await using (var target = new FileStream(Path.Combine(directory, fileName), FileMode.CreateNew, FileAccess.Write, FileShare.None))
            await content.CopyToAsync(target, cancellationToken);

        return $"/{UploadsSegment}/{folder}/{fileName}";
    }

    public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var prefix = $"/{UploadsSegment}/";
        if (!relativePath.StartsWith(prefix, StringComparison.Ordinal)) return Task.CompletedTask;

        var root = UploadsRoot;
        var full = Path.GetFullPath(Path.Combine(root, relativePath[prefix.Length..].Replace('/', Path.DirectorySeparatorChar)));

        // Chống path traversal ("/uploads/../appsettings.json"): chỉ xóa tệp nằm trong thư mục uploads.
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return Task.CompletedTask;

        if (File.Exists(full)) File.Delete(full);
        return Task.CompletedTask;
    }
}

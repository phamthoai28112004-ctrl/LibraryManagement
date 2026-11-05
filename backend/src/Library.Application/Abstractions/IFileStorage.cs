namespace Library.Application.Abstractions;

/// <summary>Lưu và xóa tệp tải lên (hiện cài đặt bằng thư mục wwwroot/uploads).</summary>
public interface IFileStorage
{
    /// <summary>Lưu nội dung vào thư mục con <paramref name="folder"/> với tên ngẫu nhiên; trả về đường dẫn tương đối dạng "/uploads/{folder}/{guid}{ext}".</summary>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    /// <summary>Xóa tệp theo đường dẫn do <see cref="SaveAsync"/> trả về; bỏ qua nếu không tồn tại hoặc đường dẫn không hợp lệ.</summary>
    Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default);
}

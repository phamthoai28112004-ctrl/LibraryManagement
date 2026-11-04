namespace Library.Application.Features.Admin;

public interface ICauHinhService
{
    /// <summary>Đọc quy định (cache IMemoryCache, xóa khi cập nhật).</summary>
    Task<QuyDinh> LayQuyDinhAsync(CancellationToken cancellationToken = default);

    /// <summary>Ghi quy định, xóa cache và ghi NhatKy trong cùng giao tác.</summary>
    Task CapNhatQuyDinhAsync(QuyDinh quyDinh, CancellationToken cancellationToken = default);

    /// <summary>Đọc một khóa tùy ý (vd NgayChayTacVuNen); null nếu chưa có.</summary>
    Task<string?> LayGiaTriAsync(string maKhoa, CancellationToken cancellationToken = default);

    /// <summary>Ghi một khóa tùy ý (tạo mới nếu chưa có), xóa cache.</summary>
    Task DatGiaTriAsync(string maKhoa, string giaTri, CancellationToken cancellationToken = default);
}

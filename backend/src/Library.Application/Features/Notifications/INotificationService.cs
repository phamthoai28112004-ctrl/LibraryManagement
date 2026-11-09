using Library.Application.Common;
using Library.Application.Features.Notifications.Dtos;

namespace Library.Application.Features.Notifications;

public interface INotificationService
{
    /// <summary>
    /// Thêm thông báo vào DbContext hiện tại, <b>không</b> tự SaveChanges để đi chung giao tác của người gọi.
    /// Bạn đọc không có tài khoản (<paramref name="maNguoiDung"/> null) thì bỏ qua.
    /// </summary>
    void Them(int? maNguoiDung, string tieuDe, string noiDung);

    Task<DanhSachThongBaoDto> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default);

    Task MarkReadAsync(int maThongBao, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(CancellationToken cancellationToken = default);
}

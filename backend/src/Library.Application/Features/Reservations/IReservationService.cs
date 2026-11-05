using Library.Domain.Entities;

namespace Library.Application.Features.Reservations;

/// <summary>
/// Phần xử lý đặt trước mà Phase 5 cần khi bản sao được trả về. Phase 6 bổ sung đặt trước / hủy / hết hạn giữ.
/// </summary>
public interface IReservationService
{
    /// <summary>
    /// Bản sao vừa được trả (nguyên vẹn): nếu đầu sách có DatTruoc <c>DangCho</c> sớm nhất (theo NgayDat) thì
    /// bản sao → <c>DangGiu</c>, DatTruoc → <c>DangGiuSach</c> (MaBanSaoGiu, HanGiu) và tạo ThongBao; ngược lại → <c>SanSang</c>.
    /// Chạy trong giao tác của người gọi, <b>không</b> tự SaveChanges.
    /// </summary>
    /// <returns>true nếu bản sao được chuyển cho người đặt trước.</returns>
    Task<bool> XuLyBanSaoDuocTraAsync(BanSao banSao, CancellationToken cancellationToken = default);
}

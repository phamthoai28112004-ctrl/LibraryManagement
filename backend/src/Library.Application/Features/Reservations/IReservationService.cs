using Library.Application.Common;
using Library.Application.Features.Reservations.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Features.Reservations;

public interface IReservationService
{
    /// <summary>QD09: bạn đọc đặt trước một đầu sách đã hết bản SanSang.</summary>
    Task<KetQuaDatTruocDto> CreateAsync(TaoDatTruocRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<DatTruocDto>> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default);

    Task<PagedResult<DatTruocDto>> ListAsync(ReservationListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Bạn đọc hủy đặt trước của mình, thủ thư/admin hủy được mọi đặt trước. Đang giữ sách thì chuyển bản sao cho người kế tiếp.</summary>
    Task CancelAsync(int maDatTruoc, CancellationToken cancellationToken = default);

    /// <summary>Tác vụ nền: DatTruoc quá HanGiu → HetHan, chuyển bản sao cho người kế tiếp. Trả về số đặt trước đã xử lý.</summary>
    Task<int> XuLyHetHanGiuAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Bản sao vừa được giải phóng (trả nguyên vẹn, hủy giữ, hết hạn giữ): nếu đầu sách có DatTruoc <c>DangCho</c> sớm nhất (theo NgayDat) thì
    /// bản sao → <c>DangGiu</c>, DatTruoc → <c>DangGiuSach</c> (MaBanSaoGiu, HanGiu) và tạo ThongBao; ngược lại → <c>SanSang</c>.
    /// Chạy trong giao tác của người gọi, <b>không</b> tự SaveChanges. Khi xử lý nhiều bản sao cùng đầu sách,
    /// người gọi phải SaveChanges sau mỗi bản để truy vấn hàng chờ thấy được lượt vừa chuyển.
    /// </summary>
    /// <returns>true nếu bản sao được chuyển cho người đặt trước.</returns>
    Task<bool> XuLyBanSaoDuocTraAsync(BanSao banSao, CancellationToken cancellationToken = default);
}

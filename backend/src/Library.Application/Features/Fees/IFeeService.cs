using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Fees.Dtos;

namespace Library.Application.Features.Fees;

public interface IFeeService
{
    /// <summary>Số ngày trễ = max(0, NgàyTrả − HạnTrả).</summary>
    int TinhSoNgayTre(DateOnly hanTra, DateOnly ngayTra);

    /// <summary>QD05: <c>min(max(0, NgàyTrả − HạnTrả) × đơn giá, GiáBìa)</c>; đơn giá lấy từ <paramref name="quyDinh"/>.</summary>
    decimal TinhPhiTreHan(DateOnly hanTra, DateOnly ngayTra, decimal giaBia, QuyDinh quyDinh);

    Task<PagedResult<KhoanPhiDto>> ListAsync(FeeListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Mọi khoản phí của bạn đọc đăng nhập, mới nhất trước.</summary>
    Task<PagedResult<KhoanPhiDto>> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default);

    /// <summary>Thu phí: chỉ khoản ChuaThanhToan. Ghi NhatKy.</summary>
    Task<KhoanPhiDto> PayAsync(int maKhoanPhi, CancellationToken cancellationToken = default);

    /// <summary>Miễn phí (Admin): chỉ khoản ChuaThanhToan, bắt buộc lý do. Ghi NhatKy.</summary>
    Task<KhoanPhiDto> WaiveAsync(int maKhoanPhi, MienPhiRequest request, CancellationToken cancellationToken = default);
}

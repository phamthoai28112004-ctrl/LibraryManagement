using Library.Application.Common;
using Library.Application.Features.BorrowRequests.Dtos;
using Library.Application.Features.Loans.Dtos;

namespace Library.Application.Features.BorrowRequests;

public interface IBorrowRequestService
{
    /// <summary>QD08 + QD10: bạn đọc đăng ký mượn một đầu sách còn bản SanSang; hệ thống giữ 1 bản cho họ.</summary>
    Task<YeuCauMuonDto> CreateAsync(TaoYeuCauMuonRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<YeuCauMuonDto>> ListMineAsync(PagingQuery query, CancellationToken cancellationToken = default);

    Task<PagedResult<YeuCauMuonDto>> ListAsync(BorrowRequestListQuery query, CancellationToken cancellationToken = default);

    /// <summary>Giao sách: lập phiếu mượn nguồn TrucTuyen (giao tác; kiểm tra lại QD08 bên trong giao tác).</summary>
    Task<PhieuMuonDto> FulfillAsync(int maYeuCau, CancellationToken cancellationToken = default);

    /// <summary>Bạn đọc hủy yêu cầu của mình, thủ thư/admin hủy được mọi yêu cầu; bản sao trả về hoặc chuyển cho người đặt trước.</summary>
    Task CancelAsync(int maYeuCau, CancellationToken cancellationToken = default);

    /// <summary>Tác vụ nền: yêu cầu quá HanNhan → HetHan, xử lý bản sao như được trả về. Trả về số yêu cầu đã xử lý.</summary>
    Task<int> XuLyQuaHanNhanAsync(CancellationToken cancellationToken = default);
}

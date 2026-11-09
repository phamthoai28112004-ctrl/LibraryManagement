using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Loans.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Features.Loans;

public interface ILoanService
{
    /// <summary>QD08: kiểm tra điều kiện cho mượn theo số thẻ; không ném lỗi khi không đủ điều kiện, trả danh sách lý do.</summary>
    Task<EligibilityDto> CheckEligibilityAsync(string soThe, CancellationToken cancellationToken = default);

    /// <summary>Đánh giá QD08 cho một thẻ đã nạp sẵn; dùng lại ở yêu cầu mượn trực tuyến.</summary>
    Task<DanhGiaDieuKien> DanhGiaDieuKienAsync(TheThuVien the, QuyDinh quyDinh, CancellationToken cancellationToken = default);

    /// <summary>Lập phiếu mượn tại quầy (giao tác; kiểm tra lại điều kiện bên trong giao tác).</summary>
    Task<PhieuMuonDto> CreateLoanAsync(TaoPhieuMuonRequest request, CancellationToken cancellationToken = default);

    Task<PagedResult<PhieuMuonDto>> ListAsync(LoanListQuery query, CancellationToken cancellationToken = default);

    Task<PhieuMuonDto> GetAsync(int maPhieuMuon, CancellationToken cancellationToken = default);

    /// <summary>Các cuốn đang mượn/quá hạn của bạn đọc đăng nhập, kèm khả năng gia hạn (QD04).</summary>
    Task<IReadOnlyList<SachDangMuonDto>> ListMyLoansAsync(CancellationToken cancellationToken = default);

    /// <summary>Các cuốn đã kết thúc (đã trả hoặc đã báo mất) của bạn đọc đăng nhập.</summary>
    Task<PagedResult<LichSuMuonDto>> ListMyHistoryAsync(PagingQuery query, CancellationToken cancellationToken = default);

    Task<ReturnPreviewDto> ReturnPreviewAsync(string maCaBiet, CancellationToken cancellationToken = default);

    /// <summary>Nhận trả một cuốn: tính phí trễ / hư hỏng, chuyển cho người đặt trước nếu có.</summary>
    Task<KetQuaTraSachDto> ReturnAsync(TraSachRequest request, CancellationToken cancellationToken = default);

    /// <summary>QD04. Bạn đọc chỉ gia hạn sách của mình (403 nếu không); thủ thư/admin gia hạn được mọi cuốn.</summary>
    Task<KetQuaGiaHanDto> RenewAsync(int maChiTiet, CancellationToken cancellationToken = default);

    /// <summary>QD06: phí MatSach (100% giá bìa) + phí TreHan tính đến ngày báo mất, hai khoản riêng.</summary>
    Task<KetQuaBaoMatDto> ReportLostAsync(int maChiTiet, CancellationToken cancellationToken = default);
}

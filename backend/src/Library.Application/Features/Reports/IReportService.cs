using Library.Application.Common;
using Library.Application.Features.Reports.Dtos;

namespace Library.Application.Features.Reports;

public interface IReportService
{
    /// <summary>Số cuốn được mượn theo kỳ (theo ngày VN); kỳ không có lượt mượn vẫn trả về với 0.</summary>
    Task<IReadOnlyList<LuotMuonTheoKyDto>> LoansAsync(LoanReportQuery query, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BaoCaoSachMuonNhieuDto>> TopBooksAsync(TopBooksReportQuery query, CancellationToken cancellationToken = default);

    /// <summary>Các cuốn quá hạn tính đến hôm nay, kể cả cuốn tác vụ nền chưa kịp đánh dấu; trễ lâu nhất trước.</summary>
    Task<PagedResult<BaoCaoQuaHanDto>> OverdueAsync(PagingQuery query, CancellationToken cancellationToken = default);

    /// <summary>Tổng tiền theo loại phí và trạng thái, lọc theo ngày lập khoản phí.</summary>
    Task<BaoCaoPhiDto> FeesAsync(ReportRangeQuery query, CancellationToken cancellationToken = default);

    Task<DashboardDto> DashboardAsync(CancellationToken cancellationToken = default);

    Task<FileExcelDto> ExportAsync(ReportExportQuery query, CancellationToken cancellationToken = default);
}

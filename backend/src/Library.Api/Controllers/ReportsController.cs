using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Reports;
using Library.Application.Features.Reports.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Policy = "ThuThuTroLen")]
public class ReportsController(IReportService reportService) : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("loans")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<LuotMuonTheoKyDto>>>> Loans([FromQuery] LoanReportQuery query, CancellationToken ct)
        => ApiResponse.Ok(await reportService.LoansAsync(query, ct));

    [HttpGet("top-books")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BaoCaoSachMuonNhieuDto>>>> TopBooks([FromQuery] TopBooksReportQuery query, CancellationToken ct)
        => ApiResponse.Ok(await reportService.TopBooksAsync(query, ct));

    [HttpGet("overdue")]
    public async Task<ActionResult<ApiResponse<PagedResult<BaoCaoQuaHanDto>>>> Overdue([FromQuery] PagingQuery query, CancellationToken ct)
        => ApiResponse.Ok(await reportService.OverdueAsync(query, ct));

    [HttpGet("fees")]
    public async Task<ActionResult<ApiResponse<BaoCaoPhiDto>>> Fees([FromQuery] ReportRangeQuery query, CancellationToken ct)
        => ApiResponse.Ok(await reportService.FeesAsync(query, ct));

    /// <summary>Trả thẳng file .xlsx, không bọc ApiResponse; lỗi vẫn trả ApiResponse như các endpoint khác.</summary>
    [HttpGet("export")]
    public async Task<IActionResult> Export([FromQuery] ReportExportQuery query, CancellationToken ct)
    {
        var file = await reportService.ExportAsync(query, ct);
        return File(file.NoiDung, ExcelContentType, file.TenFile);
    }
}

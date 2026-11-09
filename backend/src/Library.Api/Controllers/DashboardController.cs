using Library.Api.Common;
using Library.Application.Features.Reports;
using Library.Application.Features.Reports.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = "ThuThuTroLen")]
public class DashboardController(IReportService reportService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<DashboardDto>>> Get(CancellationToken ct)
        => ApiResponse.Ok(await reportService.DashboardAsync(ct));
}

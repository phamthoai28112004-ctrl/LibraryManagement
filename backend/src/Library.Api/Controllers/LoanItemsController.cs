using Library.Api.Common;
using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/loan-items")]
public class LoanItemsController(ILoanService loanService) : ControllerBase
{
    /// <summary>Bạn đọc gia hạn sách của mình; thủ thư/admin gia hạn được mọi cuốn (quyền sở hữu kiểm tra trong service).</summary>
    [HttpPost("{id:int}/renew")]
    [Authorize(Roles = "Admin,ThuThu,BanDoc")]
    public async Task<ActionResult<ApiResponse<KetQuaGiaHanDto>>> Renew(int id, CancellationToken ct)
        => ApiResponse.Ok(await loanService.RenewAsync(id, ct), "Gia hạn thành công.");

    [HttpPost("{id:int}/report-lost")]
    [Authorize(Policy = "ThuThuTroLen")]
    public async Task<ActionResult<ApiResponse<KetQuaBaoMatDto>>> ReportLost(int id, CancellationToken ct)
        => ApiResponse.Ok(await loanService.ReportLostAsync(id, ct), "Đã ghi nhận mất sách và lập phí bồi thường.");
}

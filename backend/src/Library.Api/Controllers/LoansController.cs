using Library.Api.Common;
using Library.Application.Common;
using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/loans")]
[Authorize(Policy = "ThuThuTroLen")]
public class LoansController(ILoanService loanService) : ControllerBase
{
    /// <summary>Kiểm tra điều kiện cho mượn (QD08) theo số thẻ.</summary>
    [HttpGet("eligibility/{soThe}")]
    public async Task<ActionResult<ApiResponse<EligibilityDto>>> Eligibility(string soThe, CancellationToken ct)
        => ApiResponse.Ok(await loanService.CheckEligibilityAsync(soThe, ct));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<PhieuMuonDto>>> Create(TaoPhieuMuonRequest request, CancellationToken ct)
    {
        var phieu = await loanService.CreateLoanAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse.Ok(phieu, "Lập phiếu mượn thành công."));
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<PhieuMuonDto>>>> List([FromQuery] LoanListQuery query, CancellationToken ct)
        => ApiResponse.Ok(await loanService.ListAsync(query, ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<PhieuMuonDto>>> Get(int id, CancellationToken ct)
        => ApiResponse.Ok(await loanService.GetAsync(id, ct));

    [HttpGet("return-preview/{maCaBiet}")]
    public async Task<ActionResult<ApiResponse<ReturnPreviewDto>>> ReturnPreview(string maCaBiet, CancellationToken ct)
        => ApiResponse.Ok(await loanService.ReturnPreviewAsync(maCaBiet, ct));

    [HttpPost("return")]
    public async Task<ActionResult<ApiResponse<KetQuaTraSachDto>>> Return(TraSachRequest request, CancellationToken ct)
        => ApiResponse.Ok(await loanService.ReturnAsync(request, ct), "Đã nhận trả sách.");
}

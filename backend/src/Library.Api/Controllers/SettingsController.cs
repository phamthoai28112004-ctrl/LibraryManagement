using Library.Api.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Admin.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Library.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize(Policy = "ChiAdmin")]
public class SettingsController(ICauHinhService cauHinhService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<QuyDinh>>> Get(CancellationToken ct)
        => ApiResponse.Ok(await cauHinhService.LayQuyDinhAsync(ct));

    [HttpPut]
    public async Task<ActionResult<ApiResponse<QuyDinh>>> Update(CapNhatQuyDinhRequest request, CancellationToken ct)
    {
        // Validator đã đảm bảo mọi trường có giá trị dương.
        var quyDinh = new QuyDinh
        {
            SoThangHieuLucThe = request.SoThangHieuLucThe!.Value,
            SoCuonToiDa = request.SoCuonToiDa!.Value,
            SoNgayMuon = request.SoNgayMuon!.Value,
            SoLanGiaHanToiDa = request.SoLanGiaHanToiDa!.Value,
            SoNgayGiaHan = request.SoNgayGiaHan!.Value,
            PhiTreHanMoiNgay = request.PhiTreHanMoiNgay!.Value,
            SoDatTruocToiDa = request.SoDatTruocToiDa!.Value,
            SoNgayGiuDatTruoc = request.SoNgayGiuDatTruoc!.Value,
            SoNgayNhanYeuCauMuon = request.SoNgayNhanYeuCauMuon!.Value,
        };

        await cauHinhService.CapNhatQuyDinhAsync(quyDinh, ct);
        return ApiResponse.Ok(await cauHinhService.LayQuyDinhAsync(ct), "Cập nhật quy định thành công.");
    }
}

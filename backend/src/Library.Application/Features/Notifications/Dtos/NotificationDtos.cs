using Library.Application.Common;

namespace Library.Application.Features.Notifications.Dtos;

public record ThongBaoDto(int MaThongBao, string TieuDe, string NoiDung, bool DaDoc, DateTime NgayTao);

/// <summary>Trang thông báo kèm tổng số chưa đọc (chuông trên header).</summary>
public class DanhSachThongBaoDto : PagedResult<ThongBaoDto>
{
    public int SoChuaDoc { get; init; }
}

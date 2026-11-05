using Library.Application.Common;
using Library.Domain.Enums;

namespace Library.Application.Features.Fees.Dtos;

public class FeeListQuery : PagingQuery
{
    public TrangThaiPhi? TrangThai { get; set; }
    public int? MaBanDoc { get; set; }
    public LoaiPhi? LoaiPhi { get; set; }
}

public record KhoanPhiDto(
    int MaKhoanPhi,
    int MaBanDoc,
    string HoTenBanDoc,
    int? MaChiTiet,
    string? MaCaBiet,
    string? TenSach,
    LoaiPhi LoaiPhi,
    decimal SoTien,
    DateTime NgayLap,
    TrangThaiPhi TrangThai,
    DateTime? NgayThanhToan,
    string? GhiChu);

public record MienPhiRequest(string LyDo);

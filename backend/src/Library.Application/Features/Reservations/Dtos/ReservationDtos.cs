using Library.Application.Common;
using Library.Domain.Enums;

namespace Library.Application.Features.Reservations.Dtos;

public class ReservationListQuery : PagingQuery
{
    public TrangThaiDatTruoc? TrangThai { get; set; }
    public int? MaDauSach { get; set; }
}

public record TaoDatTruocRequest(int MaDauSach);

/// <param name="ViTri">Vị trí trong hàng chờ của đầu sách (bắt đầu từ 1); null nếu không ở trạng thái DangCho.</param>
public record DatTruocDto(
    int MaDatTruoc,
    int MaBanDoc,
    string HoTenBanDoc,
    int MaDauSach,
    string TenSach,
    DateTime NgayDat,
    int? MaBanSaoGiu,
    string? MaCaBietGiu,
    DateTime? HanGiu,
    TrangThaiDatTruoc TrangThai,
    int? ViTri);

public record KetQuaDatTruocDto(DatTruocDto DatTruoc, int ViTri);

using System.Linq.Expressions;
using Library.Application.Features.Reservations.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;

namespace Library.Application.Features.Reservations;

public static class ReservationMappings
{
    /// <summary>Vị trí hàng chờ tính bằng subquery tương quan nên không phát sinh N+1.</summary>
    public static Expression<Func<DatTruoc, DatTruocDto>> DatTruocExpr(IQueryable<DatTruoc> tatCa) => d => new DatTruocDto(
        d.MaDatTruoc,
        d.MaBanDoc,
        d.BanDoc.HoTen,
        d.MaDauSach,
        d.DauSach.TenSach,
        d.NgayDat,
        d.MaBanSaoGiu,
        d.BanSaoGiu != null ? d.BanSaoGiu.MaCaBiet : null,
        d.HanGiu,
        d.TrangThai,
        d.TrangThai == TrangThaiDatTruoc.DangCho
            ? tatCa.Count(x => x.MaDauSach == d.MaDauSach
                               && x.TrangThai == TrangThaiDatTruoc.DangCho
                               && (x.NgayDat < d.NgayDat || (x.NgayDat == d.NgayDat && x.MaDatTruoc <= d.MaDatTruoc)))
            : null);
}

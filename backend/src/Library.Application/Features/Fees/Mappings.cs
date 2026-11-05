using System.Linq.Expressions;
using Library.Application.Features.Fees.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Features.Fees;

public static class FeeMappings
{
    public static readonly Expression<Func<KhoanPhi, KhoanPhiDto>> DtoExpr = f => new KhoanPhiDto(
        f.MaKhoanPhi,
        f.MaBanDoc,
        f.BanDoc.HoTen,
        f.MaChiTiet,
        f.ChiTiet == null ? null : f.ChiTiet.BanSao.MaCaBiet,
        f.ChiTiet == null ? null : f.ChiTiet.BanSao.DauSach.TenSach,
        f.LoaiPhi,
        f.SoTien,
        f.NgayLap,
        f.TrangThai,
        f.NgayThanhToan,
        f.GhiChu);
}

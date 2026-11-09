using System.Linq.Expressions;
using Library.Application.Features.Inventory.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;

namespace Library.Application.Features.Inventory;

public static class InventoryMappings
{
    public static readonly Expression<Func<DotKiemKe, DotKiemKeDto>> DotExpr = d => new DotKiemKeDto(
        d.MaDotKiemKe,
        d.TenDot,
        d.PhamVi,
        d.NgayBatDau,
        d.NgayKetThuc,
        d.TrangThai,
        d.MaNguoiTao,
        d.NguoiTao.HoTen,
        d.ChiTiets.Count(c => c.KetQua == null || c.KetQua != KetQuaKiemKe.Thua),
        d.ChiTiets.Count(c => c.KetQua == KetQuaKiemKe.CoMat || c.KetQua == KetQuaKiemKe.HuHong),
        d.ChiTiets.Count(c => c.KetQua == KetQuaKiemKe.CoMat),
        d.ChiTiets.Count(c => c.KetQua == KetQuaKiemKe.HuHong),
        d.ChiTiets.Count(c => c.KetQua == KetQuaKiemKe.Thieu),
        d.ChiTiets.Count(c => c.KetQua == KetQuaKiemKe.Thua));

    public static readonly Expression<Func<ChiTietKiemKe, ChiTietKiemKeDto>> ChiTietExpr = c => new ChiTietKiemKeDto(
        c.MaBanSao,
        c.BanSao.MaCaBiet,
        c.BanSao.MaDauSach,
        c.BanSao.DauSach.TenSach,
        c.BanSao.ViTriKe,
        c.TrangThaiHeThong,
        c.BanSao.TrangThai,
        c.KetQua,
        c.ThoiGianQuet,
        c.GhiChu);
}

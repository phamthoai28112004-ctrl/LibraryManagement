using System.Linq.Expressions;
using Library.Application.Features.Loans.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Features.Loans;

public static class LoanMappings
{
    public static readonly Expression<Func<PhieuMuon, PhieuMuonDto>> PhieuMuonExpr = p => new PhieuMuonDto(
        p.MaPhieuMuon,
        p.MaThe,
        p.TheThuVien.SoThe,
        p.TheThuVien.MaBanDoc,
        p.TheThuVien.BanDoc.HoTen,
        p.MaThuThu,
        p.ThuThu.HoTen,
        p.NgayMuon,
        p.Nguon,
        p.TrangThai,
        p.GhiChu,
        p.ChiTiets.OrderBy(c => c.MaChiTiet).Select(c => new ChiTietMuonDto(
            c.MaChiTiet,
            c.MaBanSao,
            c.BanSao.MaCaBiet,
            c.BanSao.MaDauSach,
            c.BanSao.DauSach.TenSach,
            c.HanTra,
            c.NgayTra,
            c.SoLanGiaHan,
            c.TrangThai,
            c.TinhTrangKhiTra)).ToList());
}

using System.Linq.Expressions;
using Library.Application.Features.Books.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;

namespace Library.Application.Features.Books;

public static class BookMappings
{
    // Toàn bộ số liệu (tác giả, số bản) nằm trong một câu SELECT nên không phát sinh N+1 khi lặp trên danh sách.
    public static readonly Expression<Func<DauSach, BookListItemDto>> ListItemExpr = x => new BookListItemDto(
        x.MaDauSach,
        x.ISBN,
        x.TenSach,
        x.DauSachTacGias.OrderBy(a => a.ThuTu).Select(a => a.TacGia.TenTacGia).ToList(),
        x.MaTheLoai,
        x.TheLoai.TenTheLoai,
        x.MaNXB,
        x.NhaXuatBan != null ? x.NhaXuatBan.TenNXB : null,
        x.NamXuatBan,
        x.GiaBia,
        x.AnhBia,
        x.BanSaos.Count(b => b.TrangThai == TrangThaiBanSao.SanSang),
        x.BanSaos.Count(b => b.TrangThai != TrangThaiBanSao.ThanhLy));

    public static readonly Expression<Func<DauSach, BookDetailDto>> DetailExpr = x => new BookDetailDto(
        x.MaDauSach,
        x.ISBN,
        x.TenSach,
        x.DauSachTacGias.OrderBy(a => a.ThuTu).Select(a => new TacGiaTomTatDto(a.MaTacGia, a.TacGia.TenTacGia)).ToList(),
        x.MaTheLoai,
        x.TheLoai.TenTheLoai,
        x.MaNXB,
        x.NhaXuatBan != null ? x.NhaXuatBan.TenNXB : null,
        x.NamXuatBan,
        x.SoTrang,
        x.NgonNgu,
        x.GiaBia,
        x.AnhBia,
        x.MoTa,
        x.NgayTao,
        x.BanSaos.Count(b => b.TrangThai == TrangThaiBanSao.SanSang),
        x.BanSaos.Count(b => b.TrangThai != TrangThaiBanSao.ThanhLy),
        x.DatTruocs.Count(d => d.TrangThai == TrangThaiDatTruoc.DangCho));

    public static readonly Expression<Func<BanSao, BanSaoDto>> BanSaoDtoExpr = x => new BanSaoDto(
        x.MaBanSao, x.MaCaBiet, x.MaDauSach, x.DauSach.TenSach, x.ViTriKe, x.TrangThai, x.NgayNhap, x.GhiChu);
}

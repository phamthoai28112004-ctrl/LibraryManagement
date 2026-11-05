using System.Linq.Expressions;
using Library.Application.Features.Catalog.Dtos;
using Library.Domain.Entities;

namespace Library.Application.Features.Catalog;

public static class CatalogMappings
{
    // Dùng Expression để EF dịch thẳng thành SELECT (kèm COUNT con), không nạp entity rồi map.
    public static readonly Expression<Func<TacGia, TacGiaDto>> TacGiaDtoExpr =
        x => new TacGiaDto(x.MaTacGia, x.TenTacGia, x.NamSinh, x.QuocTich, x.TieuSu, x.DauSachTacGias.Count);

    public static readonly Expression<Func<TheLoai, TheLoaiDto>> TheLoaiDtoExpr =
        x => new TheLoaiDto(x.MaTheLoai, x.TenTheLoai, x.MoTa, x.DauSachs.Count);

    public static readonly Expression<Func<NhaXuatBan, NhaXuatBanDto>> NhaXuatBanDtoExpr =
        x => new NhaXuatBanDto(x.MaNXB, x.TenNXB, x.DiaChi, x.SoDienThoai, x.Email, x.DauSachs.Count);
}

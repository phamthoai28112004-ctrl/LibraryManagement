using System.Linq.Expressions;
using Library.Application.Features.Readers.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;

namespace Library.Application.Features.Readers;

public static class ReaderMappings
{
    // Thẻ hiện tại = thẻ chưa bị thay thế; unique index có lọc bảo đảm mỗi bạn đọc có tối đa một thẻ như vậy.
    public static readonly Expression<Func<BanDoc, ReaderListItemDto>> ListItemExpr = x => new ReaderListItemDto(
        x.MaBanDoc,
        x.HoTen,
        x.LoaiBanDoc,
        x.SoGiayTo,
        x.Email,
        x.SoDienThoai,
        x.MaNguoiDung != null,
        x.TheThuViens.Where(t => t.TrangThai != TrangThaiThe.DaThayThe)
            .Select(t => new TheThuVienDto(t.MaThe, t.MaBanDoc, t.SoThe, t.NgayCap, t.NgayHetHan, t.TrangThai, t.LyDoKhoa))
            .FirstOrDefault());

    public static TheThuVienDto ToDto(this TheThuVien t)
        => new(t.MaThe, t.MaBanDoc, t.SoThe, t.NgayCap, t.NgayHetHan, t.TrangThai, t.LyDoKhoa);
}

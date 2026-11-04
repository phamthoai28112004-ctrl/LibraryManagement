using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class TheThuVien
{
    public int MaThe { get; set; }
    public string SoThe { get; set; } = null!;
    public int MaBanDoc { get; set; }
    public DateOnly NgayCap { get; set; }
    public DateOnly NgayHetHan { get; set; }
    public TrangThaiThe TrangThai { get; set; }
    public string? LyDoKhoa { get; set; }

    public BanDoc BanDoc { get; set; } = null!;
}

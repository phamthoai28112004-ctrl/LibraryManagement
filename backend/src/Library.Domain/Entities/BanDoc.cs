using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class BanDoc
{
    public int MaBanDoc { get; set; }
    public int? MaNguoiDung { get; set; }
    public string HoTen { get; set; } = null!;
    public DateOnly? NgaySinh { get; set; }
    public GioiTinh? GioiTinh { get; set; }
    public LoaiBanDoc LoaiBanDoc { get; set; }
    public string SoGiayTo { get; set; } = null!;
    public string? Email { get; set; }
    public string? SoDienThoai { get; set; }
    public string? DiaChi { get; set; }
    public DateTime NgayTao { get; set; }

    public NguoiDung? NguoiDung { get; set; }
    public ICollection<TheThuVien> TheThuViens { get; set; } = [];
}

namespace Library.Domain.Entities;

public class NhatKy
{
    public long MaNhatKy { get; set; }
    public int? MaNguoiDung { get; set; }
    public string HanhDong { get; set; } = null!;
    public string DoiTuong { get; set; } = null!;
    public string? MaDoiTuong { get; set; }
    public DateTime ThoiGian { get; set; }
    /// <summary>JSON mô tả chi tiết thay đổi.</summary>
    public string? ChiTiet { get; set; }

    public NguoiDung? NguoiDung { get; set; }
}

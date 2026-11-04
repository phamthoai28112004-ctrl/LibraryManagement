namespace Library.Domain.Entities;

public class ThongBao
{
    public int MaThongBao { get; set; }
    public int MaNguoiDung { get; set; }
    public string TieuDe { get; set; } = null!;
    public string NoiDung { get; set; } = null!;
    public bool DaDoc { get; set; }
    public DateTime NgayTao { get; set; }

    public NguoiDung NguoiDung { get; set; } = null!;
}

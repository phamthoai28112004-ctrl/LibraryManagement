namespace Library.Domain.Entities;

public class GiaHan
{
    public int MaGiaHan { get; set; }
    public int MaChiTiet { get; set; }
    public DateTime NgayGiaHan { get; set; }
    public DateOnly HanTraCu { get; set; }
    public DateOnly HanTraMoi { get; set; }
    public int MaNguoiThucHien { get; set; }

    public ChiTietPhieuMuon ChiTiet { get; set; } = null!;
    public NguoiDung NguoiThucHien { get; set; } = null!;
}

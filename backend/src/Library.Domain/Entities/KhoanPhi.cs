using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class KhoanPhi
{
    public int MaKhoanPhi { get; set; }
    public int MaBanDoc { get; set; }
    public int? MaChiTiet { get; set; }
    public LoaiPhi LoaiPhi { get; set; }
    public decimal SoTien { get; set; }
    public DateTime NgayLap { get; set; }
    public TrangThaiPhi TrangThai { get; set; } = TrangThaiPhi.ChuaThanhToan;
    public DateTime? NgayThanhToan { get; set; }
    public int? MaThuThuThu { get; set; }
    public string? GhiChu { get; set; }

    public BanDoc BanDoc { get; set; } = null!;
    public ChiTietPhieuMuon? ChiTiet { get; set; }
    public NguoiDung? ThuThuThu { get; set; }
}

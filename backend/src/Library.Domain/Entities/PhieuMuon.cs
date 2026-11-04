using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class PhieuMuon
{
    public int MaPhieuMuon { get; set; }
    public int MaThe { get; set; }
    public int MaThuThu { get; set; }
    public DateTime NgayMuon { get; set; }
    public NguonPhieuMuon Nguon { get; set; }
    public TrangThaiPhieuMuon TrangThai { get; set; }
    public string? GhiChu { get; set; }

    public TheThuVien TheThuVien { get; set; } = null!;
    public NguoiDung ThuThu { get; set; } = null!;
    public ICollection<ChiTietPhieuMuon> ChiTiets { get; set; } = [];
}

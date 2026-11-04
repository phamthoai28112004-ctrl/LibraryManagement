using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class ChiTietPhieuMuon
{
    public int MaChiTiet { get; set; }
    public int MaPhieuMuon { get; set; }
    public int MaBanSao { get; set; }
    public DateOnly HanTra { get; set; }
    public DateTime? NgayTra { get; set; }
    public byte SoLanGiaHan { get; set; }
    public TrangThaiChiTietMuon TrangThai { get; set; }
    public TinhTrangKhiTra? TinhTrangKhiTra { get; set; }
    public int? MaThuThuNhan { get; set; }

    public PhieuMuon PhieuMuon { get; set; } = null!;
    public BanSao BanSao { get; set; } = null!;
    public NguoiDung? ThuThuNhan { get; set; }
    public ICollection<GiaHan> GiaHans { get; set; } = [];
}

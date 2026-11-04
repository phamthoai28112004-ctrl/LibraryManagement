using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class YeuCauMuon
{
    public int MaYeuCau { get; set; }
    public int MaBanDoc { get; set; }
    public int MaBanSao { get; set; }
    public DateTime NgayYeuCau { get; set; }
    public DateTime HanNhan { get; set; }
    public TrangThaiYeuCauMuon TrangThai { get; set; }
    public int? MaPhieuMuon { get; set; }

    public BanDoc BanDoc { get; set; } = null!;
    public BanSao BanSao { get; set; } = null!;
    public PhieuMuon? PhieuMuon { get; set; }
}

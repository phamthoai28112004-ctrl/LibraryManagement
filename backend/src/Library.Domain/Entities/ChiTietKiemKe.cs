using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class ChiTietKiemKe
{
    public int MaDotKiemKe { get; set; }
    public int MaBanSao { get; set; }
    public TrangThaiBanSao TrangThaiHeThong { get; set; }
    public KetQuaKiemKe? KetQua { get; set; }
    public DateTime? ThoiGianQuet { get; set; }
    public string? GhiChu { get; set; }

    public DotKiemKe DotKiemKe { get; set; } = null!;
    public BanSao BanSao { get; set; } = null!;
}

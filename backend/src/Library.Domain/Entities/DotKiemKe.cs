using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class DotKiemKe
{
    public int MaDotKiemKe { get; set; }
    public string TenDot { get; set; } = null!;
    public string? PhamVi { get; set; }
    public DateTime NgayBatDau { get; set; }
    public DateTime? NgayKetThuc { get; set; }
    public TrangThaiKiemKe TrangThai { get; set; }
    public int MaNguoiTao { get; set; }

    public NguoiDung NguoiTao { get; set; } = null!;
    public ICollection<ChiTietKiemKe> ChiTiets { get; set; } = [];
}

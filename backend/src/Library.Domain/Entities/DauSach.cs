namespace Library.Domain.Entities;

public class DauSach
{
    public int MaDauSach { get; set; }
    public string? ISBN { get; set; }
    public string TenSach { get; set; } = null!;
    public int MaTheLoai { get; set; }
    public int? MaNXB { get; set; }
    public short? NamXuatBan { get; set; }
    public int? SoTrang { get; set; }
    public string? NgonNgu { get; set; }
    public decimal GiaBia { get; set; }
    public string? AnhBia { get; set; }
    public string? MoTa { get; set; }
    public DateTime NgayTao { get; set; }
    public bool DaXoa { get; set; }

    public TheLoai TheLoai { get; set; } = null!;
    public NhaXuatBan? NhaXuatBan { get; set; }
    public ICollection<DauSachTacGia> DauSachTacGias { get; set; } = [];
    public ICollection<BanSao> BanSaos { get; set; } = [];
    public ICollection<DatTruoc> DatTruocs { get; set; } = [];
}

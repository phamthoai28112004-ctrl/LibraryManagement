namespace Library.Domain.Entities;

public class TacGia
{
    public int MaTacGia { get; set; }
    public string TenTacGia { get; set; } = null!;
    public short? NamSinh { get; set; }
    public string? QuocTich { get; set; }
    public string? TieuSu { get; set; }

    public ICollection<DauSachTacGia> DauSachTacGias { get; set; } = [];
}

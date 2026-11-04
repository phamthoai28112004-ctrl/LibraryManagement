namespace Library.Domain.Entities;

/// <summary>Bảng nối DauSach_TacGia.</summary>
public class DauSachTacGia
{
    public int MaDauSach { get; set; }
    public int MaTacGia { get; set; }
    public byte ThuTu { get; set; } = 1;

    public DauSach DauSach { get; set; } = null!;
    public TacGia TacGia { get; set; } = null!;
}

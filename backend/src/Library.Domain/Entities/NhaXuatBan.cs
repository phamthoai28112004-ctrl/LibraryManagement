namespace Library.Domain.Entities;

public class NhaXuatBan
{
    public int MaNXB { get; set; }
    public string TenNXB { get; set; } = null!;
    public string? DiaChi { get; set; }
    public string? SoDienThoai { get; set; }
    public string? Email { get; set; }

    public ICollection<DauSach> DauSachs { get; set; } = [];
}

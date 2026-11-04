namespace Library.Domain.Entities;

public class TheLoai
{
    public int MaTheLoai { get; set; }
    public string TenTheLoai { get; set; } = null!;
    public string? MoTa { get; set; }

    public ICollection<DauSach> DauSachs { get; set; } = [];
}

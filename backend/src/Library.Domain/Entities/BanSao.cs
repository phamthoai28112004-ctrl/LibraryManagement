using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class BanSao
{
    public int MaBanSao { get; set; }
    public string MaCaBiet { get; set; } = null!;
    public int MaDauSach { get; set; }
    public string? ViTriKe { get; set; }
    public TrangThaiBanSao TrangThai { get; set; }
    public DateOnly NgayNhap { get; set; }
    public string? GhiChu { get; set; }
    public byte[] RowVersion { get; set; } = null!;

    public DauSach DauSach { get; set; } = null!;
}

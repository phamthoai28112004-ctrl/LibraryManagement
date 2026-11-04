using Library.Domain.Enums;

namespace Library.Domain.Entities;

public class DatTruoc
{
    public int MaDatTruoc { get; set; }
    public int MaBanDoc { get; set; }
    public int MaDauSach { get; set; }
    public DateTime NgayDat { get; set; }
    public int? MaBanSaoGiu { get; set; }
    public DateTime? HanGiu { get; set; }
    public TrangThaiDatTruoc TrangThai { get; set; }

    public BanDoc BanDoc { get; set; } = null!;
    public DauSach DauSach { get; set; } = null!;
    public BanSao? BanSaoGiu { get; set; }
}

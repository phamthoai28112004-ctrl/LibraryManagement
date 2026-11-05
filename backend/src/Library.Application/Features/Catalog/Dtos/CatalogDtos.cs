using Library.Application.Common;

namespace Library.Application.Features.Catalog.Dtos;

/// <summary>Query chung cho danh sách tác giả / thể loại / NXB.</summary>
public class CatalogListQuery : PagingQuery
{
    public string? Keyword { get; set; }

    /// <summary>true: trả toàn bộ trong một trang (cho dropdown), bỏ qua page/pageSize.</summary>
    public bool All { get; set; }
}

// ---- Tác giả ----
public record TacGiaDto(int MaTacGia, string TenTacGia, short? NamSinh, string? QuocTich, string? TieuSu, int SoDauSach);

public record LuuTacGiaRequest(string TenTacGia, int? NamSinh, string? QuocTich, string? TieuSu);

// ---- Thể loại ----
public record TheLoaiDto(int MaTheLoai, string TenTheLoai, string? MoTa, int SoDauSach);

public record LuuTheLoaiRequest(string TenTheLoai, string? MoTa);

// ---- Nhà xuất bản ----
public record NhaXuatBanDto(int MaNXB, string TenNXB, string? DiaChi, string? SoDienThoai, string? Email, int SoDauSach);

public record LuuNhaXuatBanRequest(string TenNXB, string? DiaChi, string? SoDienThoai, string? Email);

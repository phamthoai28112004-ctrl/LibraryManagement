using Library.Application.Common;

namespace Library.Application.Features.Books.Dtos;

/// <summary>Bộ lọc tra cứu GET /api/books (SPEC mục 5).</summary>
public class BookListQuery : PagingQuery
{
    public static class Sorts
    {
        public const string Newest = "newest";
        public const string Title = "title";
        public const string Popular = "popular";

        public static readonly IReadOnlyList<string> All = [Newest, Title, Popular];
    }

    /// <summary>Tìm theo tên sách, ISBN hoặc tên tác giả.</summary>
    public string? Keyword { get; set; }
    public int? AuthorId { get; set; }
    public int? CategoryId { get; set; }
    public int? PublisherId { get; set; }

    /// <summary>Năm xuất bản.</summary>
    public int? Year { get; set; }

    /// <summary>true: còn bản sẵn sàng; false: hết bản sẵn sàng; null: không lọc.</summary>
    public bool? Available { get; set; }

    /// <summary>newest (mặc định) | title | popular (nhiều lượt mượn trong 30 ngày gần nhất).</summary>
    public string? Sort { get; set; }
}

public record BookListItemDto(
    int MaDauSach,
    string? ISBN,
    string TenSach,
    IReadOnlyList<string> TacGias,
    int MaTheLoai,
    string TenTheLoai,
    int? MaNXB,
    string? TenNXB,
    short? NamXuatBan,
    decimal GiaBia,
    string? AnhBia,
    int SoBanSanSang,
    int TongSoBan);

public record TopBookDto(BookListItemDto Sach, int SoLuotMuon);

public record TacGiaTomTatDto(int MaTacGia, string TenTacGia);

public record BookDetailDto(
    int MaDauSach,
    string? ISBN,
    string TenSach,
    IReadOnlyList<TacGiaTomTatDto> TacGias,
    int MaTheLoai,
    string TenTheLoai,
    int? MaNXB,
    string? TenNXB,
    short? NamXuatBan,
    int? SoTrang,
    string? NgonNgu,
    decimal GiaBia,
    string? AnhBia,
    string? MoTa,
    DateTime NgayTao,
    int SoBanSanSang,
    int TongSoBan,
    int SoNguoiDangCho);

/// <summary>Body POST/PUT /api/books. <c>MaTacGias</c> theo thứ tự hiển thị.</summary>
public record LuuDauSachRequest(
    string? ISBN,
    string TenSach,
    int MaTheLoai,
    int? MaNXB,
    int? NamXuatBan,
    int? SoTrang,
    string? NgonNgu,
    decimal GiaBia,
    string? MoTa,
    IReadOnlyList<int> MaTacGias);

/// <summary>Kết quả xóa: <c>XoaCung = false</c> nghĩa là đầu sách đã từng phát sinh mượn/đặt nên chỉ ẩn (xóa mềm).</summary>
public record XoaDauSachResultDto(bool XoaCung);

public record AnhBiaDto(string AnhBia);

/// <summary>Tệp tải lên, tách khỏi IFormFile để tầng Application không phụ thuộc ASP.NET.</summary>
public record FileUpload(Stream Content, string FileName, string ContentType, long Length);

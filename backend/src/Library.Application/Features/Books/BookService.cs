using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Books.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Library.Application.Features.Books;

public class BookService(
    IAppDbContext db,
    IClock clock,
    IFileStorage fileStorage,
    IOptions<FileStorageOptions> storageOptions,
    ILogger<BookService> logger) : IBookService
{
    private const int TopWindowDays = 30;
    private const int TopMax = 50;
    private const string CoverFolder = "covers";

    // ---------------- Tra cứu ----------------

    public async Task<PagedResult<BookListItemDto>> SearchAsync(BookListQuery query, CancellationToken cancellationToken = default)
    {
        var books = db.DauSachs.AsNoTracking().Where(x => !x.DaXoa);

        if (query.Keyword.ChuanHoaTuKhoa() is { } keyword)
            books = books.Where(x => x.TenSach.Contains(keyword)
                                     || (x.ISBN != null && x.ISBN.Contains(keyword))
                                     || x.DauSachTacGias.Any(a => a.TacGia.TenTacGia.Contains(keyword)));

        if (query.AuthorId is { } authorId) books = books.Where(x => x.DauSachTacGias.Any(a => a.MaTacGia == authorId));
        if (query.CategoryId is { } categoryId) books = books.Where(x => x.MaTheLoai == categoryId);
        if (query.PublisherId is { } publisherId) books = books.Where(x => x.MaNXB == publisherId);
        if (query.Year is { } year) books = books.Where(x => x.NamXuatBan == (short)year);

        if (query.Available is { } available)
            books = available
                ? books.Where(x => x.BanSaos.Any(b => b.TrangThai == TrangThaiBanSao.SanSang))
                : books.Where(x => !x.BanSaos.Any(b => b.TrangThai == TrangThaiBanSao.SanSang));

        var total = await books.CountAsync(cancellationToken);

        // Luôn thêm MaDauSach làm khóa phụ để phân trang ổn định khi giá trị sắp xếp trùng nhau.
        var ordered = query.Sort switch
        {
            BookListQuery.Sorts.Title => books.OrderBy(x => x.TenSach).ThenBy(x => x.MaDauSach),
            BookListQuery.Sorts.Popular => SapXepPhoBien(books),
            _ => books.OrderByDescending(x => x.NgayTao).ThenByDescending(x => x.MaDauSach),
        };

        var items = await ordered
            .Skip(query.Skip).Take(query.PageSize)
            .Select(BookMappings.ListItemExpr)
            .ToListAsync(cancellationToken);

        return new PagedResult<BookListItemDto> { Items = items, Page = query.Page, PageSize = query.PageSize, TotalItems = total };
    }

    private IOrderedQueryable<DauSach> SapXepPhoBien(IQueryable<DauSach> books)
    {
        var since = clock.UtcNow.AddDays(-TopWindowDays);
        return books
            .OrderByDescending(x => db.ChiTietPhieuMuons.Count(c => c.BanSao.MaDauSach == x.MaDauSach && c.PhieuMuon.NgayMuon >= since))
            .ThenByDescending(x => x.NgayTao)
            .ThenByDescending(x => x.MaDauSach);
    }

    public async Task<BookDetailDto> GetAsync(int id, CancellationToken cancellationToken = default)
        => await db.DauSachs.AsNoTracking()
               .Where(x => x.MaDauSach == id && !x.DaXoa)
               .Select(BookMappings.DetailExpr)
               .FirstOrDefaultAsync(cancellationToken)
           ?? throw new NotFoundException("Không tìm thấy đầu sách.");

    public async Task<IReadOnlyList<TopBookDto>> TopAsync(int top, CancellationToken cancellationToken = default)
    {
        top = Math.Clamp(top, 1, TopMax);
        var since = clock.UtcNow.AddDays(-TopWindowDays);

        // Truy vấn 1: đếm lượt mượn theo đầu sách. Truy vấn 2: nạp thông tin hiển thị cho đúng các đầu sách đó.
        var counts = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.NgayMuon >= since && !c.BanSao.DauSach.DaXoa)
            .GroupBy(c => c.BanSao.MaDauSach)
            .Select(g => new { MaDauSach = g.Key, SoLuot = g.Count() })
            .OrderByDescending(x => x.SoLuot).ThenBy(x => x.MaDauSach)
            .Take(top)
            .ToListAsync(cancellationToken);
        if (counts.Count == 0) return [];

        var ids = counts.Select(c => c.MaDauSach).ToList();
        var byId = (await db.DauSachs.AsNoTracking()
                .Where(x => ids.Contains(x.MaDauSach))
                .Select(BookMappings.ListItemExpr)
                .ToListAsync(cancellationToken))
            .ToDictionary(x => x.MaDauSach);

        return counts.Select(c => new TopBookDto(byId[c.MaDauSach], c.SoLuot)).ToList();
    }

    // ---------------- Thêm / sửa / xóa ----------------

    public async Task<BookDetailDto> CreateAsync(LuuDauSachRequest request, CancellationToken cancellationToken = default)
    {
        var isbn = Isbn.Chuan(request.ISBN);
        await KiemTraTrungIsbnAsync(isbn, null, cancellationToken);
        var maTacGias = await KiemTraThamChieuAsync(request, cancellationToken);

        var book = new DauSach { NgayTao = clock.UtcNow };
        Gan(book, request, isbn);
        GanTacGia(book, maTacGias);

        db.DauSachs.Add(book);
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(book.MaDauSach, cancellationToken);
    }

    public async Task<BookDetailDto> UpdateAsync(int id, LuuDauSachRequest request, CancellationToken cancellationToken = default)
    {
        var book = await db.DauSachs.Include(x => x.DauSachTacGias)
                       .FirstOrDefaultAsync(x => x.MaDauSach == id && !x.DaXoa, cancellationToken)
                   ?? throw new NotFoundException("Không tìm thấy đầu sách.");

        var isbn = Isbn.Chuan(request.ISBN);
        await KiemTraTrungIsbnAsync(isbn, id, cancellationToken);
        var maTacGias = await KiemTraThamChieuAsync(request, cancellationToken);

        Gan(book, request, isbn);
        GanTacGia(book, maTacGias);

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<XoaDauSachResultDto> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await db.DauSachs.FirstOrDefaultAsync(x => x.MaDauSach == id && !x.DaXoa, cancellationToken)
                   ?? throw new NotFoundException("Không tìm thấy đầu sách.");

        // Ngoài lịch sử mượn (SPEC), đặt trước / yêu cầu mượn / kiểm kê cũng giữ khóa ngoại tới đầu sách hoặc bản sao
        // nên coi là "đã phát sinh" để không xóa cứng gây lỗi ràng buộc.
        var daPhatSinh =
            await db.ChiTietPhieuMuons.AnyAsync(c => c.BanSao.MaDauSach == id, cancellationToken)
            || await db.YeuCauMuons.AnyAsync(y => y.BanSao.MaDauSach == id, cancellationToken)
            || await db.DatTruocs.AnyAsync(d => d.MaDauSach == id, cancellationToken)
            || await db.ChiTietKiemKes.AnyAsync(k => k.BanSao.MaDauSach == id, cancellationToken);

        if (daPhatSinh)
        {
            book.DaXoa = true;
            await db.SaveChangesAsync(cancellationToken);
            return new XoaDauSachResultDto(false);
        }

        var anhBia = book.AnhBia;
        db.BanSaos.RemoveRange(await db.BanSaos.Where(b => b.MaDauSach == id).ToListAsync(cancellationToken));
        db.DauSachs.Remove(book); // DauSach_TacGia xóa theo cascade
        await db.SaveChangesAsync(cancellationToken);

        await XoaTepAnhAsync(anhBia, cancellationToken);
        return new XoaDauSachResultDto(true);
    }

    // ---------------- Ảnh bìa ----------------

    public async Task<AnhBiaDto> UploadCoverAsync(int id, FileUpload file, CancellationToken cancellationToken = default)
    {
        var book = await db.DauSachs.FirstOrDefaultAsync(x => x.MaDauSach == id && !x.DaXoa, cancellationToken)
                   ?? throw new NotFoundException("Không tìm thấy đầu sách.");

        var maxBytes = Math.Max(1, storageOptions.Value.MaxCoverSizeMb) * 1024L * 1024L;
        var (extension, buffer) = await DocVaKiemTraAnhAsync(file, maxBytes, cancellationToken);

        string newPath;
        await using (buffer)
            newPath = await fileStorage.SaveAsync(buffer, CoverFolder, extension, cancellationToken);

        var oldPath = book.AnhBia;
        try
        {
            book.AnhBia = newPath;
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await XoaTepAnhAsync(newPath, CancellationToken.None); // không để lại tệp mồ côi
            throw;
        }

        await XoaTepAnhAsync(oldPath, cancellationToken);
        return new AnhBiaDto(newPath);
    }

    private static readonly Dictionary<string, string[]> ContentTypesByExtension = new()
    {
        [".jpg"] = ["image/jpeg", "image/jpg", "image/pjpeg"],
        [".jpeg"] = ["image/jpeg", "image/jpg", "image/pjpeg"],
        [".png"] = ["image/png"],
        [".webp"] = ["image/webp"],
    };

    /// <summary>Kiểm tra đuôi tệp, content type, dung lượng và chữ ký nhị phân; trả về đuôi chuẩn hóa và bản sao trong bộ nhớ.</summary>
    private static async Task<(string Extension, MemoryStream Buffer)> DocVaKiemTraAnhAsync(
        FileUpload file, long maxBytes, CancellationToken cancellationToken)
    {
        if (file.Length <= 0) throw new BusinessRuleException("Tệp ảnh bìa rỗng.");
        if (file.Length > maxBytes)
            throw new BusinessRuleException($"Ảnh bìa vượt quá dung lượng tối đa {maxBytes / 1024 / 1024} MB.");

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!ContentTypesByExtension.TryGetValue(extension, out var contentTypes))
            throw new BusinessRuleException("Chỉ chấp nhận ảnh định dạng JPG, PNG hoặc WEBP.");
        if (!contentTypes.Contains((file.ContentType ?? "").ToLowerInvariant()))
            throw new BusinessRuleException("Loại nội dung của tệp không khớp với đuôi tệp.");

        // Không tin Length do client khai: đọc tối đa maxBytes + 1 byte rồi mới kết luận.
        var buffer = new MemoryStream();
        var chunk = new byte[16 * 1024];
        int read;
        while ((read = await file.Content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                await buffer.DisposeAsync();
                throw new BusinessRuleException($"Ảnh bìa vượt quá dung lượng tối đa {maxBytes / 1024 / 1024} MB.");
            }
            buffer.Write(chunk, 0, read);
        }

        if (!KhopChuKy(extension, buffer.GetBuffer().AsSpan(0, (int)buffer.Length)))
        {
            await buffer.DisposeAsync();
            throw new BusinessRuleException("Nội dung tệp không phải ảnh JPG, PNG hoặc WEBP hợp lệ.");
        }

        buffer.Position = 0;
        return (extension == ".jpeg" ? ".jpg" : extension, buffer);
    }

    private static bool KhopChuKy(string extension, ReadOnlySpan<byte> data) => extension switch
    {
        ".jpg" or ".jpeg" => data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF,
        ".png" => data.Length >= 8 && data[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
        ".webp" => data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data[8..12].SequenceEqual("WEBP"u8),
        _ => false,
    };

    private async Task XoaTepAnhAsync(string? path, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(path)) return;
        try
        {
            await fileStorage.DeleteAsync(path, cancellationToken);
        }
        catch (Exception ex)
        {
            // Dữ liệu đã nhất quán; tệp thừa chỉ tốn chỗ nên ghi log chứ không làm hỏng thao tác của người dùng.
            logger.LogWarning(ex, "Không xóa được tệp ảnh bìa {Path}", path);
        }
    }

    // ---------------- Hỗ trợ ----------------

    private async Task KiemTraTrungIsbnAsync(string? isbn, int? boQuaId, CancellationToken cancellationToken)
    {
        if (isbn is null) return;
        // Tính cả đầu sách đã xóa mềm vì unique index áp dụng cho mọi dòng.
        if (await db.DauSachs.AnyAsync(x => x.ISBN == isbn && x.MaDauSach != boQuaId, cancellationToken))
            throw new ConflictException("ISBN đã tồn tại trong thư viện.");
    }

    /// <summary>Kiểm tra thể loại / NXB / tác giả tồn tại; trả danh sách mã tác giả đã bỏ trùng, giữ thứ tự.</summary>
    private async Task<List<int>> KiemTraThamChieuAsync(LuuDauSachRequest request, CancellationToken cancellationToken)
    {
        var loi = new List<string>();

        if (!await db.TheLoais.AnyAsync(x => x.MaTheLoai == request.MaTheLoai, cancellationToken))
            loi.Add("Thể loại không tồn tại.");

        if (request.MaNXB is { } maNxb && !await db.NhaXuatBans.AnyAsync(x => x.MaNXB == maNxb, cancellationToken))
            loi.Add("Nhà xuất bản không tồn tại.");

        var maTacGias = request.MaTacGias.Distinct().ToList();
        if (maTacGias.Count > 0)
        {
            var tonTai = await db.TacGias.Where(x => maTacGias.Contains(x.MaTacGia)).Select(x => x.MaTacGia).ToListAsync(cancellationToken);
            var thieu = maTacGias.Except(tonTai).ToList();
            if (thieu.Count > 0) loi.Add($"Tác giả không tồn tại: {string.Join(", ", thieu)}.");
        }

        if (loi.Count > 0) throw new BusinessRuleException("Dữ liệu đầu sách không hợp lệ.", loi);
        return maTacGias;
    }

    private static void Gan(DauSach book, LuuDauSachRequest r, string? isbn)
    {
        book.ISBN = isbn;
        book.TenSach = r.TenSach.Trim();
        book.MaTheLoai = r.MaTheLoai;
        book.MaNXB = r.MaNXB;
        book.NamXuatBan = (short?)r.NamXuatBan;
        book.SoTrang = r.SoTrang;
        book.NgonNgu = r.NgonNgu.Gon();
        book.GiaBia = r.GiaBia;
        book.MoTa = r.MoTa.Gon();
    }

    /// <summary>Đồng bộ danh sách tác giả theo thứ tự mới. Sửa tại chỗ thay vì xóa rồi thêm lại để tránh trùng khóa trong ChangeTracker.</summary>
    private static void GanTacGia(DauSach book, List<int> maTacGias)
    {
        foreach (var cu in book.DauSachTacGias.Where(x => !maTacGias.Contains(x.MaTacGia)).ToList())
            book.DauSachTacGias.Remove(cu);

        for (var i = 0; i < maTacGias.Count; i++)
        {
            var thuTu = (byte)(i + 1);
            var dong = book.DauSachTacGias.FirstOrDefault(x => x.MaTacGia == maTacGias[i]);
            if (dong is null) book.DauSachTacGias.Add(new DauSachTacGia { MaTacGia = maTacGias[i], ThuTu = thuTu });
            else dong.ThuTu = thuTu;
        }
    }
}

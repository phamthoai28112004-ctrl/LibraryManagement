using System.Text.Json;
using Library.Application.Abstractions;
using Library.Application.Features.Books;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Persistence.Seed;

/// <summary>
/// Seed thể loại, tác giả, NXB, đầu sách và bản sao từ các tệp JSON nhúng trong assembly
/// (<c>Persistence/Seed/data/*.json</c>). Từng bảng chỉ được seed khi còn trống nên chạy lại nhiều lần vẫn an toàn.
/// </summary>
public class CatalogSeeder(AppDbContext db, IClock clock, ILogger<CatalogSeeder> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private record TheLoaiSeed(string Ten, string? MoTa);
    private record NhaXuatBanSeed(string Ten, string? DiaChi);
    private record TacGiaSeed(string Ten, short? NamSinh, string? QuocTich, string? TieuSu);
    private record DauSachSeed(
        string Ten, string? Isbn, string TheLoai, List<string> TacGia, string? Nxb, short? NamXuatBan,
        string? NgonNgu, decimal GiaBia, string? MoTa, int SoBanSao, string? ViTriKe, string? AnhBia);

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedDanhMucAsync(cancellationToken);
        await SeedDauSachAsync(cancellationToken);
        await SeedAnhBiaAsync(cancellationToken);
    }

    private async Task SeedDanhMucAsync(CancellationToken cancellationToken)
    {
        if (!await db.TheLoais.AnyAsync(cancellationToken))
            db.TheLoais.AddRange(Doc<TheLoaiSeed>("the-loai").Select(x => new TheLoai { TenTheLoai = x.Ten, MoTa = x.MoTa }));

        if (!await db.NhaXuatBans.AnyAsync(cancellationToken))
            db.NhaXuatBans.AddRange(Doc<NhaXuatBanSeed>("nha-xuat-ban").Select(x => new NhaXuatBan { TenNXB = x.Ten, DiaChi = x.DiaChi }));

        if (!await db.TacGias.AnyAsync(cancellationToken))
            db.TacGias.AddRange(Doc<TacGiaSeed>("tac-gia").Select(x => new TacGia
            {
                TenTacGia = x.Ten, NamSinh = x.NamSinh, QuocTich = x.QuocTich, TieuSu = x.TieuSu,
            }));

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedDauSachAsync(CancellationToken cancellationToken)
    {
        if (await db.DauSachs.AnyAsync(cancellationToken)) return;

        var theLoai = await db.TheLoais.AsNoTracking().ToDictionaryAsync(x => x.TenTheLoai, x => x.MaTheLoai, cancellationToken);
        var nxb = await db.NhaXuatBans.AsNoTracking().ToDictionaryAsync(x => x.TenNXB, x => x.MaNXB, cancellationToken);
        var tacGia = await db.TacGias.AsNoTracking().ToDictionaryAsync(x => x.TenTacGia, x => x.MaTacGia, cancellationToken);

        var maLonNhat = await db.BanSaos.Where(x => x.MaCaBiet.StartsWith(MaCaBiet.Prefix) && x.MaCaBiet.Length == 8)
            .OrderByDescending(x => x.MaCaBiet).Select(x => x.MaCaBiet).FirstOrDefaultAsync(cancellationToken);
        var soCaBiet = MaCaBiet.SoLonNhat(maLonNhat);

        var sach = Doc<DauSachSeed>("dau-sach");
        var bayGio = clock.UtcNow;
        var homNay = clock.Today;
        var soDauSach = 0;
        var soBanSao = 0;

        for (var i = 0; i < sach.Count; i++)
        {
            var s = sach[i];
            if (!theLoai.TryGetValue(s.TheLoai, out var maTheLoai))
            {
                logger.LogWarning("Seed: bỏ qua \"{Ten}\" vì thể loại \"{TheLoai}\" không tồn tại.", s.Ten, s.TheLoai);
                continue;
            }

            var book = new DauSach
            {
                ISBN = Isbn.Chuan(s.Isbn),
                TenSach = s.Ten,
                MaTheLoai = maTheLoai,
                MaNXB = s.Nxb is not null && nxb.TryGetValue(s.Nxb, out var maNxb) ? maNxb : null,
                NamXuatBan = s.NamXuatBan,
                NgonNgu = s.NgonNgu,
                GiaBia = s.GiaBia,
                MoTa = s.MoTa,
                // Rải ngày tạo để sắp xếp "mới nhất" có ý nghĩa (sách cuối danh sách là mới nhất).
                NgayTao = bayGio.AddDays(-(sach.Count - i)),
            };

            var thuTu = (byte)0;
            foreach (var ten in s.TacGia.Distinct())
            {
                if (!tacGia.TryGetValue(ten, out var maTacGia))
                {
                    logger.LogWarning("Seed: \"{Sach}\" tham chiếu tác giả \"{TacGia}\" không tồn tại.", s.Ten, ten);
                    continue;
                }
                book.DauSachTacGias.Add(new DauSachTacGia { MaTacGia = maTacGia, ThuTu = ++thuTu });
            }

            var ngayNhap = homNay.AddDays(-(15 + i * 7 % 330));
            for (var c = 0; c < s.SoBanSao; c++)
            {
                book.BanSaos.Add(new BanSao
                {
                    MaCaBiet = MaCaBiet.Format(++soCaBiet),
                    ViTriKe = s.ViTriKe,
                    TrangThai = TrangThaiBanSao.SanSang,
                    NgayNhap = ngayNhap,
                });
                soBanSao++;
            }

            db.DauSachs.Add(book);
            soDauSach++;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seed: đã thêm {SoDauSach} đầu sách và {SoBanSao} bản sao.", soDauSach, soBanSao);
    }

    /// <summary>
    /// Gán ảnh bìa mẫu cho đầu sách (khớp theo tên) đang chưa có ảnh. Chạy cả khi DB đã seed từ trước nên
    /// ảnh mới thêm vào dau-sach.json cũng được bổ sung; không bao giờ ghi đè ảnh do thủ thư tải lên.
    /// </summary>
    private async Task SeedAnhBiaAsync(CancellationToken cancellationToken)
    {
        var anhTheoTen = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var s in Doc<DauSachSeed>("dau-sach"))
        {
            if (string.IsNullOrEmpty(s.AnhBia)) continue;
            if (SeedCovers.Exists(s.AnhBia)) anhTheoTen[s.Ten] = s.AnhBia;
            else logger.LogWarning("Seed: thiếu tệp ảnh bìa \"{AnhBia}\" của \"{Ten}\".", s.AnhBia, s.Ten);
        }
        if (anhTheoTen.Count == 0) return;

        var tenSach = anhTheoTen.Keys.ToList();
        var books = await db.DauSachs.Where(x => x.AnhBia == null && tenSach.Contains(x.TenSach)).ToListAsync(cancellationToken);
        if (books.Count == 0) return;

        foreach (var book in books)
            book.AnhBia = SeedCovers.UrlFor(anhTheoTen[book.TenSach]);

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seed: đã gán ảnh bìa mẫu cho {SoDauSach} đầu sách.", books.Count);
    }

    private static List<T> Doc<T>(string ten)
    {
        var resource = $"seed/{ten}.json";
        using var stream = typeof(CatalogSeeder).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Thiếu tệp seed nhúng \"{resource}\".");
        return JsonSerializer.Deserialize<List<T>>(stream, JsonOptions)
               ?? throw new InvalidOperationException($"Tệp seed \"{resource}\" không hợp lệ.");
    }
}

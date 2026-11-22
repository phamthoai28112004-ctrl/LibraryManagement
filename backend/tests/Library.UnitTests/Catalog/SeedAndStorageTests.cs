using Library.Application.Features.Books;
using Library.Domain.Enums;
using Library.Infrastructure.Persistence;
using Library.Infrastructure.Persistence.Seed;
using Library.Infrastructure.Services;
using Library.UnitTests.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;

namespace Library.UnitTests.Catalog;

public class SeedTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    [Fact]
    public async Task Seed_DungSoLuongTheoSpec_VaGiaBiaTrongKhoang()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(12, await db.TheLoais.CountAsync());
        Assert.Equal(40, await db.TacGias.CountAsync());
        Assert.Equal(10, await db.NhaXuatBans.CountAsync());
        Assert.Equal(150, await db.DauSachs.CountAsync());
        Assert.False(await db.DauSachs.AnyAsync(x => x.GiaBia < 50_000 || x.GiaBia > 300_000));
        Assert.False(await db.DauSachs.AnyAsync(x => x.DauSachTacGias.Count == 0));

        var soBan = await db.DauSachs.Select(x => x.BanSaos.Count).ToListAsync();
        Assert.All(soBan, n => Assert.InRange(n, 1, 5));
        Assert.True(soBan.Count(n => n == 1) >= 5, "Cần một số đầu sách chỉ có 1 bản để demo đặt trước.");
        // Trạng thái bản sao do phiếu mượn và đặt trước mẫu quyết định, chi tiết nhất quán kiểm ở LoanSeedTests và ReservationSeedTests.
        Assert.False(await db.BanSaos.AnyAsync(x => x.TrangThai == TrangThaiBanSao.ThanhLy));
    }

    [Fact]
    public async Task Seed_MaCaBietDungDinhDangVaKhongTrung_ChayLaiKhongNhanDoi()
    {
        await _host.SeedAsync();
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var ma = await db.BanSaos.Select(x => x.MaCaBiet).ToListAsync();

        Assert.Equal(ma.Count, ma.Distinct().Count());
        Assert.All(ma, m => Assert.Matches("^CB[0-9]{6}$", m));
        Assert.Equal(150, await db.DauSachs.CountAsync());
        Assert.Equal(40, await db.TacGias.CountAsync());
    }

    [Fact]
    public async Task Seed_ISBNDaChuanHoa_KhongTrung_TenSachKhongTrung()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var isbn = await db.DauSachs.Where(x => x.ISBN != null).Select(x => x.ISBN!).ToListAsync();
        var ten = await db.DauSachs.Select(x => x.TenSach).ToListAsync();

        Assert.NotEmpty(isbn);
        Assert.All(isbn, i => Assert.True(Isbn.HopLe(i) && Isbn.Chuan(i) == i, $"ISBN chưa chuẩn hóa: {i}"));
        Assert.Equal(isbn.Count, isbn.Distinct().Count());
        Assert.Equal(ten.Count, ten.Distinct().Count());
    }

    [Fact]
    public async Task Seed_GanAnhBiaMau_BoSungChoSachThieu_KhongGhiDeAnhDaTaiLen()
    {
        await _host.SeedAsync();

        int maDaTaiLen, maBiXoaAnh;
        string anhCu;
        await using (var scope = _host.NewScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var coAnh = await db.DauSachs.Where(x => x.AnhBia != null).OrderBy(x => x.MaDauSach).ToListAsync();

            Assert.NotEmpty(coAnh);
            Assert.All(coAnh, x =>
            {
                Assert.StartsWith(SeedCovers.RequestPath + "/", x.AnhBia);
                Assert.True(SeedCovers.Exists(x.AnhBia![(SeedCovers.RequestPath.Length + 1)..]), $"Thiếu tệp nhúng cho {x.AnhBia}");
            });

            // Một cuốn được thủ thư thay ảnh, một cuốn mất ảnh (vd. DB seed trước khi có ảnh mẫu).
            maDaTaiLen = coAnh[0].MaDauSach;
            coAnh[0].AnhBia = "/uploads/covers/tu-tai.jpg";
            maBiXoaAnh = coAnh[1].MaDauSach;
            anhCu = coAnh[1].AnhBia!;
            coAnh[1].AnhBia = null;
            await db.SaveChangesAsync();
        }

        await _host.SeedAsync();

        await using var scope2 = _host.NewScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal("/uploads/covers/tu-tai.jpg", (await db2.DauSachs.FindAsync(maDaTaiLen))!.AnhBia);
        Assert.Equal(anhCu, (await db2.DauSachs.FindAsync(maBiXoaAnh))!.AnhBia);
    }

    [Fact]
    public async Task Seed_BangDauSachDaCoDuLieu_KhongSeedLaiSachVaKhongDungMaCu()
    {
        await using (var scope = _host.NewScope())
        {
            // DB đã có dữ liệu từ trước: một bản sao CB000500 thuộc đầu sách khác.
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var nen = await CatalogData.TaoNenAsync(db);
            var cu = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Sách có sẵn", 0);
            var ban = CatalogData.MoiBanSao(db, TrangThaiBanSao.SanSang);
            ban.MaCaBiet = "CB000500";
            cu.BanSaos.Add(ban);
            await db.SaveChangesAsync();
        }

        await _host.SeedAsync(); // bảng DauSach đã có dữ liệu nên seed sách bị bỏ qua, không đụng mã cũ

        await using var scope2 = _host.NewScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db2.DauSachs.CountAsync());
        Assert.Equal(["CB000500"], await db2.BanSaos.Select(x => x.MaCaBiet).ToListAsync());
    }
}

public class LocalFileStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "library-tests-" + Guid.NewGuid().ToString("N"));
    private readonly string _webRoot;

    public LocalFileStorageTests()
    {
        _webRoot = Path.Combine(_root, "wwwroot");
        Directory.CreateDirectory(_webRoot);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, recursive: true);
    }

    private sealed class FakeEnv(string root, string webRoot) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "Test";
        public IFileProvider WebRootFileProvider { get; set; } = null!;
        public string WebRootPath { get; set; } = webRoot;
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
    }

    private LocalFileStorage Storage() => new(new FakeEnv(_root, _webRoot));

    [Fact]
    public async Task Save_GhiVaoUploadsFolder_TraDuongDanTuongDoi_RoiXoaDuoc()
    {
        var storage = Storage();

        var path = await storage.SaveAsync(new MemoryStream([1, 2, 3]), "covers", ".png");

        Assert.Matches("^/uploads/covers/[0-9a-f]{32}\\.png$", path);
        var full = Path.Combine(_webRoot, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        Assert.Equal([1, 2, 3], await File.ReadAllBytesAsync(full));

        await storage.DeleteAsync(path);
        Assert.False(File.Exists(full));
        await storage.DeleteAsync(path); // xóa lần hai không lỗi
    }

    [Fact]
    public async Task Delete_ChongPathTraversalVaDuongDanNgoaiUploads()
    {
        var storage = Storage();
        var ngoai = Path.Combine(_webRoot, "appsettings.json");
        await File.WriteAllTextAsync(ngoai, "{}");
        var khac = Path.Combine(_webRoot, "uploads-khac");
        Directory.CreateDirectory(khac);
        await File.WriteAllTextAsync(Path.Combine(khac, "a.txt"), "x");

        await storage.DeleteAsync("/uploads/../appsettings.json");
        await storage.DeleteAsync("/uploads/covers/../../appsettings.json");
        await storage.DeleteAsync("/uploads/../uploads-khac/a.txt");
        await storage.DeleteAsync("/appsettings.json");

        Assert.True(File.Exists(ngoai));
        Assert.True(File.Exists(Path.Combine(khac, "a.txt")));
    }

    [Theory]
    [InlineData("..", ".png")]
    [InlineData("a/b", ".png")]
    [InlineData("covers", ".png/../x")]
    [InlineData("covers", "png")]
    public async Task Save_ThuMucHoacDuoiKhongHopLe_NemLoi(string folder, string ext)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Storage().SaveAsync(new MemoryStream([1]), folder, ext));
    }
}

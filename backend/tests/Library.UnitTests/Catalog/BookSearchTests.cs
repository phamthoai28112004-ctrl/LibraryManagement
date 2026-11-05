using Library.Application.Common;
using Library.Application.Features.Books;
using Library.Application.Features.Books.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Catalog;

public class BookSearchTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private record Bo(CatalogData.Nen Nen, DauSach CleanCode, DauSach Refactoring, DauSach ChiPheo, DauSach HetSach);

    /// <summary>4 đầu sách: 2 sách lập trình (còn bản), 1 văn học, 1 lập trình hết bản sẵn sàng (đang mượn).</summary>
    private static async Task<Bo> TaoBoAsync(AppDbContext db)
    {
        var nen = await CatalogData.TaoNenAsync(db);
        var now = DateTime.UtcNow;
        var cc = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Clean Code", 3, "9780132350884", [nen.MaTacGia1], nen.MaNXB, 2008, now.AddDays(-30));
        var rf = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Refactoring", 1, "9780134757599", [nen.MaTacGia2], null, 2018, now.AddDays(-20));
        var cp = await CatalogData.TaoSachAsync(db, nen.MaTheLoai2, "Chí Phèo", 2, null, [nen.MaTacGia3], nen.MaNXB, 2015, now.AddDays(-10));
        var het = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Hết sách", 0, null, [nen.MaTacGia1, nen.MaTacGia2], null, 2018, now.AddDays(-5));
        het.BanSaos.Add(CatalogData.MoiBanSao(db, TrangThaiBanSao.DangMuon));
        het.BanSaos.Add(CatalogData.MoiBanSao(db, TrangThaiBanSao.ThanhLy));
        await db.SaveChangesAsync();
        return new Bo(nen, cc, rf, cp, het);
    }

    private static List<string> Ten(PagedResult<BookListItemDto> r) => r.Items.Select(x => x.TenSach).ToList();

    [Fact]
    public async Task Search_MacDinhMoiNhatTruoc_TraSoBanSanSangVaTongSoBan()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        await TaoBoAsync(db);

        var result = await service.SearchAsync(new BookListQuery());

        Assert.Equal(["Hết sách", "Chí Phèo", "Refactoring", "Clean Code"], Ten(result));
        var het = result.Items[0];
        Assert.Equal(0, het.SoBanSanSang);
        Assert.Equal(1, het.TongSoBan); // bản ThanhLy không tính vào tổng
        var cc = result.Items[3];
        Assert.Equal((3, 3), (cc.SoBanSanSang, cc.TongSoBan));
        Assert.Equal(["Robert C. Martin"], cc.TacGias);
        Assert.Equal(["Robert C. Martin", "Martin Fowler"], het.TacGias);
        Assert.Equal("Lập trình", cc.TenTheLoai);
        Assert.Equal("NXB Test", cc.TenNXB);
        Assert.Null(result.Items[2].TenNXB);
    }

    [Theory]
    [InlineData("Clean", new[] { "Clean Code" })]                       // theo tên (SQLite phân biệt hoa thường; SQL Server theo collation CI)
    [InlineData("9780134757599", new[] { "Refactoring" })]              // theo ISBN
    [InlineData("Fowler", new[] { "Hết sách", "Refactoring" })]         // theo tên tác giả
    [InlineData("Nam Cao", new[] { "Chí Phèo" })]
    [InlineData("không có", new string[0])]
    public async Task Search_TuKhoa_TimTheoTenISBNVaTacGia(string keyword, string[] expected)
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        await TaoBoAsync(db);

        var result = await service.SearchAsync(new BookListQuery { Keyword = keyword });

        Assert.Equal(expected, Ten(result));
        Assert.Equal(expected.Length, result.TotalItems);
    }

    [Fact]
    public async Task Search_LocTheoTungTieuChi()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var bo = await TaoBoAsync(db);

        Assert.Equal(["Chí Phèo"], Ten(await service.SearchAsync(new BookListQuery { CategoryId = bo.Nen.MaTheLoai2 })));
        Assert.Equal(["Hết sách", "Refactoring"], Ten(await service.SearchAsync(new BookListQuery { AuthorId = bo.Nen.MaTacGia2 })));
        Assert.Equal(["Chí Phèo", "Clean Code"], Ten(await service.SearchAsync(new BookListQuery { PublisherId = bo.Nen.MaNXB })));
        Assert.Equal(["Hết sách", "Refactoring"], Ten(await service.SearchAsync(new BookListQuery { Year = 2018 })));
        Assert.Equal(["Refactoring"], Ten(await service.SearchAsync(new BookListQuery { Year = 2018, Available = true })));
    }

    [Fact]
    public async Task Search_Available_TrueChiLayConBanSanSang_FalseChiLayHetBan()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        await TaoBoAsync(db);

        var con = await service.SearchAsync(new BookListQuery { Available = true });
        var het = await service.SearchAsync(new BookListQuery { Available = false });

        Assert.Equal(["Chí Phèo", "Refactoring", "Clean Code"], Ten(con));
        Assert.Equal(["Hết sách"], Ten(het));
    }

    [Fact]
    public async Task Search_SapXepTheoTenVaPhanTrang()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        await TaoBoAsync(db);

        var trang1 = await service.SearchAsync(new BookListQuery { Sort = "title", PageSize = 3 });
        var trang2 = await service.SearchAsync(new BookListQuery { Sort = "title", PageSize = 3, Page = 2 });

        Assert.Equal(["Chí Phèo", "Clean Code", "Hết sách"], Ten(trang1));
        Assert.Equal(["Refactoring"], Ten(trang2));
        Assert.Equal(4, trang1.TotalItems);
        Assert.Equal(2, trang2.Page);
    }

    [Fact]
    public async Task Search_Popular_XepTheoLuotMuon30NgayGanNhat_BoQuaLuotCuHon30Ngay()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var bo = await TaoBoAsync(db);
        var nguoi = await CatalogData.TaoNguoiMuonAsync(db);
        var cc = await CatalogData.MaBanSaoDauTienAsync(db, bo.CleanCode.MaDauSach);
        var rf = await CatalogData.MaBanSaoDauTienAsync(db, bo.Refactoring.MaDauSach);
        var cp = await CatalogData.MaBanSaoDauTienAsync(db, bo.ChiPheo.MaDauSach);
        // Refactoring: 2 lượt gần đây; Chí Phèo: 1 lượt gần đây; Clean Code: 5 lượt nhưng đều quá 30 ngày.
        await CatalogData.GhiMuonAsync(db, nguoi, rf, DateTime.UtcNow.AddDays(-2));
        await CatalogData.GhiMuonAsync(db, nguoi, rf, DateTime.UtcNow.AddDays(-9));
        await CatalogData.GhiMuonAsync(db, nguoi, cp, DateTime.UtcNow.AddDays(-1));
        for (var i = 0; i < 5; i++) await CatalogData.GhiMuonAsync(db, nguoi, cc, DateTime.UtcNow.AddDays(-40 - i));

        var result = await service.SearchAsync(new BookListQuery { Sort = "popular" });

        // Hòa nhau (0 lượt) thì sách mới hơn xếp trước.
        Assert.Equal(["Refactoring", "Chí Phèo", "Hết sách", "Clean Code"], Ten(result));
    }

    // ---------- Chi tiết ----------

    [Fact]
    public async Task Get_TraTacGiaTheoThuTu_SoBanSanSang_VaSoNguoiDangCho()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var bo = await TaoBoAsync(db);
        var nguoi = await CatalogData.TaoNguoiMuonAsync(db);
        db.DatTruocs.AddRange(
            new DatTruoc { MaBanDoc = nguoi.MaBanDoc, MaDauSach = bo.HetSach.MaDauSach, NgayDat = DateTime.UtcNow, TrangThai = TrangThaiDatTruoc.DangCho },
            new DatTruoc { MaBanDoc = nguoi.MaBanDoc, MaDauSach = bo.HetSach.MaDauSach, NgayDat = DateTime.UtcNow, TrangThai = TrangThaiDatTruoc.DangGiuSach },
            new DatTruoc { MaBanDoc = nguoi.MaBanDoc, MaDauSach = bo.HetSach.MaDauSach, NgayDat = DateTime.UtcNow, TrangThai = TrangThaiDatTruoc.DaHuy });
        await db.SaveChangesAsync();

        var dto = await service.GetAsync(bo.HetSach.MaDauSach);

        Assert.Equal(["Robert C. Martin", "Martin Fowler"], dto.TacGias.Select(x => x.TenTacGia));
        Assert.Equal(0, dto.SoBanSanSang);
        Assert.Equal(1, dto.SoNguoiDangCho); // chỉ tính DangCho
        Assert.Equal(100_000, dto.GiaBia);
    }

    // ---------- Top ----------

    [Fact]
    public async Task Top_ChiTinhLuotMuon30NgayVaBoDauSachDaXoa_GioiHanSoLuong()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var bo = await TaoBoAsync(db);
        var nguoi = await CatalogData.TaoNguoiMuonAsync(db);
        var cc = await CatalogData.MaBanSaoDauTienAsync(db, bo.CleanCode.MaDauSach);
        var rf = await CatalogData.MaBanSaoDauTienAsync(db, bo.Refactoring.MaDauSach);
        var cp = await CatalogData.MaBanSaoDauTienAsync(db, bo.ChiPheo.MaDauSach);
        for (var i = 0; i < 3; i++) await CatalogData.GhiMuonAsync(db, nguoi, cc, DateTime.UtcNow.AddDays(-i - 1));
        await CatalogData.GhiMuonAsync(db, nguoi, rf, DateTime.UtcNow.AddDays(-3));
        await CatalogData.GhiMuonAsync(db, nguoi, rf, DateTime.UtcNow.AddDays(-4));
        await CatalogData.GhiMuonAsync(db, nguoi, cp, DateTime.UtcNow.AddDays(-45)); // ngoài cửa sổ 30 ngày
        bo.Refactoring.DaXoa = false;
        await db.SaveChangesAsync();

        var top = await service.TopAsync(10);
        var top1 = await service.TopAsync(1);

        Assert.Equal(["Clean Code", "Refactoring"], top.Select(x => x.Sach.TenSach));
        Assert.Equal([3, 2], top.Select(x => x.SoLuotMuon));
        Assert.Equal(3, top[0].Sach.SoBanSanSang);
        Assert.Single(top1);

        bo.Refactoring.DaXoa = true;
        await db.SaveChangesAsync();
        Assert.Equal(["Clean Code"], (await service.TopAsync(10)).Select(x => x.Sach.TenSach));
    }

    [Fact]
    public async Task Top_ChuaCoLuotMuonNao_TraDanhSachRong()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        await TaoBoAsync(db);

        Assert.Empty(await service.TopAsync(10));
    }

    // ---------- N+1 ----------

    [Fact]
    public async Task Search_TrenDuLieuSeed_SoCauLenhSQLKhongPhuThuocKichThuocTrang()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(150, await db.DauSachs.CountAsync());

        async Task<int> DemCauLenh(BookListQuery q)
        {
            _host.Commands.Clear();
            var r = await service.SearchAsync(q);
            Assert.Equal(Math.Min(q.PageSize, r.TotalItems), r.Items.Count);
            Assert.All(r.Items, x => Assert.NotEmpty(x.TacGias)); // bảo đảm dữ liệu liên quan đã được nạp
            return _host.Commands.Statements.Count;
        }

        var nho = await DemCauLenh(new BookListQuery { PageSize = 2 });
        var lon = await DemCauLenh(new BookListQuery { PageSize = 100 });
        var tuKhoa = await DemCauLenh(new BookListQuery { PageSize = 100, Keyword = "a", Sort = "title" });
        var phoBien = await DemCauLenh(new BookListQuery { PageSize = 100, Sort = "popular", Available = true });

        // 1 COUNT + 1 truy vấn trang (+ 1 truy vấn cho tập tác giả nếu EF tách). Quan trọng là KHÔNG tăng theo số dòng.
        Assert.Equal(nho, lon);
        Assert.InRange(lon, 2, 3);
        Assert.InRange(tuKhoa, 2, 3);
        Assert.InRange(phoBien, 2, 3);
    }

    [Fact]
    public async Task Top_VaChiTiet_SoCauLenhCoDinh()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var nguoi = await CatalogData.TaoNguoiMuonAsync(db);
        var banSaoIds = await db.BanSaos.OrderBy(x => x.MaBanSao).Select(x => x.MaBanSao).Take(20).ToListAsync();
        foreach (var id in banSaoIds) await CatalogData.GhiMuonAsync(db, nguoi, id, DateTime.UtcNow.AddDays(-2));

        _host.Commands.Clear();
        var top = await service.TopAsync(20);
        var demTop = _host.Commands.Statements.Count;

        _host.Commands.Clear();
        await service.GetAsync(top[0].Sach.MaDauSach);
        var demChiTiet = _host.Commands.Statements.Count;

        Assert.True(top.Count > 5);
        Assert.Equal(2, demTop); // 1 truy vấn đếm lượt mượn + 1 truy vấn nạp thông tin các đầu sách
        Assert.InRange(demChiTiet, 1, 2);
    }
}

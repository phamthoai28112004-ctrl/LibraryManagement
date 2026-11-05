using Library.Application.Features.Books;
using Library.Application.Features.Books.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Catalog;

public class BookServiceTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private static LuuDauSachRequest Req(CatalogData.Nen nen, string ten = "Clean Code", string? isbn = "978-0-13-235088-4", params int[] tacGias)
        => new(isbn, ten, nen.MaTheLoai, nen.MaNXB, 2008, 464, "Tiếng Anh", 250_000, "Mô tả", tacGias);

    // ---------- Thêm ----------

    [Fact]
    public async Task Create_LuuISBNDaChuanHoa_TacGiaTheoThuTu_VaTraChiTiet()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);

        var dto = await service.CreateAsync(Req(nen, tacGias: [nen.MaTacGia2, nen.MaTacGia1, nen.MaTacGia2]));

        Assert.Equal("9780132350884", dto.ISBN);
        Assert.Equal(["Martin Fowler", "Robert C. Martin"], dto.TacGias.Select(x => x.TenTacGia));
        Assert.Equal("Lập trình", dto.TenTheLoai);
        Assert.Equal("NXB Test", dto.TenNXB);
        Assert.Equal(0, dto.SoBanSanSang);
    }

    [Fact]
    public async Task Create_ISBNTrung_Tra409_KeCaKhacDinhDangGachNgang()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        await service.CreateAsync(Req(nen, isbn: "9780132350884"));

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(Req(nen, "Bản khác", "978-0-13-235088-4")));
    }

    [Fact]
    public async Task Create_ISBNTrungVoiDauSachDaXoaMem_VanTra409()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        db.DauSachs.Add(new DauSach { TenSach = "Cũ", ISBN = "9780132350884", MaTheLoai = nen.MaTheLoai, GiaBia = 1, NgayTao = DateTime.UtcNow, DaXoa = true });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(Req(nen, isbn: "9780132350884")));
    }

    [Fact]
    public async Task Create_KhongISBN_ChoPhepNhieuSach()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);

        await service.CreateAsync(Req(nen, "A", null));
        var b = await service.CreateAsync(Req(nen, "B", " "));

        Assert.Null(b.ISBN);
    }

    [Fact]
    public async Task Create_ThamChieuKhongTonTai_Tra400KemDanhSachLoi()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);

        var request = Req(nen, tacGias: [nen.MaTacGia1, 9999]) with { MaTheLoai = 8888, MaNXB = 7777 };
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(request));

        Assert.Equal(3, ex.Errors.Count);
    }

    // ---------- Sửa ----------

    [Fact]
    public async Task Update_ThayDoiTacGiaVaThuTu_KhongLoiTrungKhoa()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        var created = await service.CreateAsync(Req(nen, tacGias: [nen.MaTacGia1, nen.MaTacGia2]));

        // Giữ A2, đổi thứ tự, bỏ A1, thêm A3.
        var updated = await service.UpdateAsync(created.MaDauSach,
            Req(nen, "Clean Code 2", "9780132350884", nen.MaTacGia3, nen.MaTacGia2));

        Assert.Equal("Clean Code 2", updated.TenSach);
        Assert.Equal(["Nam Cao", "Martin Fowler"], updated.TacGias.Select(x => x.TenTacGia));
        Assert.Equal(2, await db.DauSachTacGias.CountAsync(x => x.MaDauSach == created.MaDauSach));
    }

    [Fact]
    public async Task Update_GiuNguyenISBNCuaChinhNo_ThanhCong_DoiSangISBNCuaSachKhac_Tra409()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        var a = await service.CreateAsync(Req(nen, "A", "9780132350884"));
        await service.CreateAsync(Req(nen, "B", "9780134494166"));

        await service.UpdateAsync(a.MaDauSach, Req(nen, "A sửa", "9780132350884"));

        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(a.MaDauSach, Req(nen, "A", "9780134494166")));
    }

    [Fact]
    public async Task Update_DauSachDaXoaMemHoacKhongCo_Tra404()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        var sach = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Đã ẩn");
        sach.DaXoa = true;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(sach.MaDauSach, Req(nen)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(12345, Req(nen)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(sach.MaDauSach));
    }

    // ---------- Xóa ----------

    [Fact]
    public async Task Delete_ChuaTungPhatSinh_XoaCungKemBanSaoVaLienKetTacGia()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        var sach = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Xóa cứng", soBanSanSang: 2, tacGias: [nen.MaTacGia1]);
        sach.AnhBia = "/uploads/covers/abc.png";
        await db.SaveChangesAsync();

        var result = await service.DeleteAsync(sach.MaDauSach);

        Assert.True(result.XoaCung);
        db.ChangeTracker.Clear();
        Assert.False(await db.DauSachs.AnyAsync(x => x.MaDauSach == sach.MaDauSach));
        Assert.False(await db.BanSaos.AnyAsync(x => x.MaDauSach == sach.MaDauSach));
        Assert.False(await db.DauSachTacGias.AnyAsync(x => x.MaDauSach == sach.MaDauSach));
        Assert.True(await db.TacGias.AnyAsync(x => x.MaTacGia == nen.MaTacGia1)); // tác giả không bị xóa theo
        Assert.Contains("/uploads/covers/abc.png", _host.Files.Deleted);
    }

    [Fact]
    public async Task Delete_DaTungDuocMuon_XoaMem_AnKhoiTraCuuNhungGiuBanGhi()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        var sach = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Đã mượn");
        var nguoi = await CatalogData.TaoNguoiMuonAsync(db);
        await CatalogData.GhiMuonAsync(db, nguoi, await CatalogData.MaBanSaoDauTienAsync(db, sach.MaDauSach), DateTime.UtcNow.AddDays(-5));

        var result = await service.DeleteAsync(sach.MaDauSach);

        Assert.False(result.XoaCung);
        db.ChangeTracker.Clear();
        Assert.True(await db.DauSachs.AnyAsync(x => x.MaDauSach == sach.MaDauSach && x.DaXoa));
        Assert.Empty((await service.SearchAsync(new BookListQuery())).Items);
        Assert.Empty(_host.Files.Deleted);
    }

    [Fact]
    public async Task Delete_CoDatTruoc_XoaMem()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();
        var nen = await CatalogData.TaoNenAsync(db);
        var sach = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Có người đặt", soBanSanSang: 0);
        var nguoi = await CatalogData.TaoNguoiMuonAsync(db);
        db.DatTruocs.Add(new DatTruoc { MaBanDoc = nguoi.MaBanDoc, MaDauSach = sach.MaDauSach, NgayDat = DateTime.UtcNow, TrangThai = TrangThaiDatTruoc.DangCho });
        await db.SaveChangesAsync();

        var result = await service.DeleteAsync(sach.MaDauSach);

        Assert.False(result.XoaCung);
    }

    [Fact]
    public async Task Delete_KhongTonTaiHoacDaXoaMem_Tra404()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IBookService>();

        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(404));
    }

    // ---------- Ảnh bìa ----------

    private static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];

    private static byte[] WebpBytes()
        => [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, 0, 0];

    private static FileUpload Up(byte[] data, string name, string contentType, long? length = null)
        => new(new MemoryStream(data), name, contentType, length ?? data.Length);

    private async Task<(IBookService Service, int Id, AppDbContext Db)> SachMoiAsync(AsyncServiceScope scope)
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var nen = await CatalogData.TaoNenAsync(db);
        var sach = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Có ảnh bìa");
        return (scope.ServiceProvider.GetRequiredService<IBookService>(), sach.MaDauSach, db);
    }

    [Theory]
    [InlineData("bia.png", "image/png")]
    [InlineData("bia.JPG", "image/jpeg")]
    [InlineData("bia.jpeg", "image/jpeg")]
    [InlineData("bia.webp", "image/webp")]
    public async Task UploadCover_DinhDangHopLe_LuuVaCapNhatAnhBia(string ten, string contentType)
    {
        await using var scope = _host.NewScope();
        var (service, id, db) = await SachMoiAsync(scope);
        var data = ten.EndsWith(".png") ? PngBytes : ten.EndsWith(".webp") ? WebpBytes() : JpegBytes;

        var result = await service.UploadCoverAsync(id, Up(data, ten, contentType));

        Assert.StartsWith("/uploads/covers/", result.AnhBia);
        Assert.True(result.AnhBia.EndsWith(".jpg") || result.AnhBia.EndsWith(".png") || result.AnhBia.EndsWith(".webp"));
        Assert.Equal(data, _host.Files.Files[result.AnhBia]);
        db.ChangeTracker.Clear();
        Assert.Equal(result.AnhBia, (await db.DauSachs.FindAsync(id))!.AnhBia);
    }

    [Fact]
    public async Task UploadCover_ThayAnhMoi_XoaTepCu()
    {
        await using var scope = _host.NewScope();
        var (service, id, _) = await SachMoiAsync(scope);

        var first = await service.UploadCoverAsync(id, Up(PngBytes, "a.png", "image/png"));
        var second = await service.UploadCoverAsync(id, Up(JpegBytes, "b.jpg", "image/jpeg"));

        Assert.NotEqual(first.AnhBia, second.AnhBia);
        Assert.Equal([first.AnhBia], _host.Files.Deleted);
        Assert.Equal([second.AnhBia], _host.Files.Files.Keys);
    }

    [Theory]
    [InlineData("bia.gif", "image/gif")]          // đuôi không cho phép
    [InlineData("bia.png", "image/jpeg")]         // content type không khớp đuôi
    [InlineData("bia.png.exe", "image/png")]      // đuôi cuối là .exe
    [InlineData("bia", "image/png")]              // không có đuôi
    public async Task UploadCover_SaiDuoiHoacContentType_Tra400_KhongLuuTep(string ten, string contentType)
    {
        await using var scope = _host.NewScope();
        var (service, id, _) = await SachMoiAsync(scope);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UploadCoverAsync(id, Up(PngBytes, ten, contentType)));

        Assert.Empty(_host.Files.Files);
    }

    [Fact]
    public async Task UploadCover_NoiDungKhongPhaiAnh_Tra400()
    {
        await using var scope = _host.NewScope();
        var (service, id, _) = await SachMoiAsync(scope);
        var giaMao = System.Text.Encoding.UTF8.GetBytes("<script>alert(1)</script>");

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UploadCoverAsync(id, Up(giaMao, "bia.png", "image/png")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UploadCoverAsync(id, Up(JpegBytes, "bia.png", "image/png"))); // chữ ký JPEG nhưng đuôi PNG

        Assert.Empty(_host.Files.Files);
    }

    [Fact]
    public async Task UploadCover_VuotDungLuong_Tra400_KeCaKhiClientKhaiLength()
    {
        await using var scope = _host.NewScope();
        var (service, id, _) = await SachMoiAsync(scope);
        var lon = new byte[(2 * 1024 * 1024) + 1];
        PngBytes.CopyTo(lon, 0);

        // Length khai đúng.
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UploadCoverAsync(id, Up(lon, "bia.png", "image/png")));
        // Length khai nhỏ hơn thực tế: vẫn bị chặn khi đọc.
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UploadCoverAsync(id, Up(lon, "bia.png", "image/png", length: 100)));

        Assert.Empty(_host.Files.Files);
    }

    [Fact]
    public async Task UploadCover_TepRongHoacSachKhongTonTai()
    {
        await using var scope = _host.NewScope();
        var (service, id, _) = await SachMoiAsync(scope);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UploadCoverAsync(id, Up([], "bia.png", "image/png")));
        await Assert.ThrowsAsync<NotFoundException>(() => service.UploadCoverAsync(999, Up(PngBytes, "bia.png", "image/png")));
    }
}

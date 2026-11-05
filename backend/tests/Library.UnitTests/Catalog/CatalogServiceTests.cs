using Library.Application.Features.Catalog;
using Library.Application.Features.Catalog.Dtos;
using Library.Domain.Entities;
using Library.Domain.Exceptions;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Catalog;

public class CatalogServiceTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    // ---------- Thể loại ----------

    [Fact]
    public async Task Category_TaoTrungTen_Tra409()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<ICategoryService>();

        await service.CreateAsync(new LuuTheLoaiRequest("Lập trình", null));

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new LuuTheLoaiRequest(" Lập trình ", "mô tả")));
    }

    [Fact]
    public async Task Category_SuaGiuNguyenTenCuaChinhNo_ThanhCong()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var created = await service.CreateAsync(new LuuTheLoaiRequest("Lập trình", null));

        var updated = await service.UpdateAsync(created.MaTheLoai, new LuuTheLoaiRequest("Lập trình", "Mô tả mới"));

        Assert.Equal("Mô tả mới", updated.MoTa);
    }

    [Fact]
    public async Task Category_XoaKhiDangDuocDung_Tra409KemSoLuong_ChuaDungThiXoaDuoc()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var dung = await service.CreateAsync(new LuuTheLoaiRequest("Đang dùng", null));
        var chuaDung = await service.CreateAsync(new LuuTheLoaiRequest("Chưa dùng", null));
        db.DauSachs.Add(new DauSach { TenSach = "S", MaTheLoai = dung.MaTheLoai, GiaBia = 1000, NgayTao = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(dung.MaTheLoai));
        await service.DeleteAsync(chuaDung.MaTheLoai);

        Assert.Contains("1 đầu sách", ex.Message);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(chuaDung.MaTheLoai));
    }

    [Fact]
    public async Task Category_XoaKhiChiConDauSachDaXoaMem_VanTra409()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        var theLoai = await service.CreateAsync(new LuuTheLoaiRequest("Cũ", null));
        db.DauSachs.Add(new DauSach { TenSach = "S", MaTheLoai = theLoai.MaTheLoai, GiaBia = 1000, NgayTao = DateTime.UtcNow, DaXoa = true });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(theLoai.MaTheLoai));
    }

    [Fact]
    public async Task Category_List_LocTheoTuKhoa_VaAllTraHetTrongMotTrang()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<ICategoryService>();
        foreach (var ten in new[] { "Toán", "Văn học", "Văn hóa", "Lịch sử" })
            await service.CreateAsync(new LuuTheLoaiRequest(ten, null));

        var loc = await service.ListAsync(new CatalogListQuery { Keyword = "Văn" });
        var phanTrang = await service.ListAsync(new CatalogListQuery { PageSize = 2 });
        var all = await service.ListAsync(new CatalogListQuery { All = true, PageSize = 2 });

        Assert.Equal(2, loc.TotalItems);
        Assert.Equal(2, phanTrang.Items.Count);
        Assert.Equal(4, phanTrang.TotalItems);
        Assert.Equal(4, all.Items.Count);
        Assert.Equal(4, all.TotalItems);
    }

    // ---------- Tác giả ----------

    [Fact]
    public async Task Author_XoaKhiDangDuocDung_Tra409()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IAuthorService>();
        var tacGia = await service.CreateAsync(new LuuTacGiaRequest("Nam Cao", 1917, "Việt Nam", null));
        var theLoai = new TheLoai { TenTheLoai = "VH" };
        db.DauSachs.Add(new DauSach
        {
            TenSach = "Chí Phèo", TheLoai = theLoai, GiaBia = 1000, NgayTao = DateTime.UtcNow,
            DauSachTacGias = [new DauSachTacGia { MaTacGia = tacGia.MaTacGia }],
        });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(tacGia.MaTacGia));
        Assert.Equal(1, (await service.GetAsync(tacGia.MaTacGia)).SoDauSach);
    }

    [Fact]
    public async Task Author_CRUDCoBan()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IAuthorService>();

        var created = await service.CreateAsync(new LuuTacGiaRequest("  Tô Hoài ", 1920, null, " "));
        var updated = await service.UpdateAsync(created.MaTacGia, new LuuTacGiaRequest("Tô Hoài", 1920, "Việt Nam", "Nhà văn"));
        await service.DeleteAsync(created.MaTacGia);

        Assert.Equal("Tô Hoài", created.TenTacGia);
        Assert.Null(created.TieuSu);
        Assert.Equal("Việt Nam", updated.QuocTich);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(created.MaTacGia));
        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(created.MaTacGia, new LuuTacGiaRequest("x", null, null, null)));
    }

    // ---------- Nhà xuất bản ----------

    [Fact]
    public async Task Publisher_TrungTen_Tra409_VaXoaKhiDangDung_Tra409()
    {
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IPublisherService>();
        var nxb = await service.CreateAsync(new LuuNhaXuatBanRequest("NXB Trẻ", "TP.HCM", null, null));
        var theLoai = new TheLoai { TenTheLoai = "VH" };
        db.DauSachs.Add(new DauSach { TenSach = "S", TheLoai = theLoai, MaNXB = nxb.MaNXB, GiaBia = 1000, NgayTao = DateTime.UtcNow });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new LuuNhaXuatBanRequest("NXB Trẻ", null, null, null)));
        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(nxb.MaNXB));
    }
}

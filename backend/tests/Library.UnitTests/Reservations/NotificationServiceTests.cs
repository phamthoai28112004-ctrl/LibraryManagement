using Library.Application.Common;
using Library.Application.Features.Notifications;
using Library.Domain.Exceptions;
using Library.UnitTests.Loans;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Reservations;

public class NotificationServiceTests : LoanTestBase
{
    private async Task ThemAsync(int? maNguoiDung, int soLuong = 1)
    {
        await using var scope = Host.NewScope();
        var notifications = Service<INotificationService>(scope);
        for (var i = 0; i < soLuong; i++) notifications.Them(maNguoiDung, $"Tiêu đề {i}", "Nội dung");
        await Db(scope).SaveChangesAsync();
    }

    private async Task<int> IdDauTienAsync(int maNguoiDung)
    {
        await using var scope = Host.NewScope();
        return await Db(scope).ThongBaos.Where(t => t.MaNguoiDung == maNguoiDung).Select(t => t.MaThongBao).FirstAsync();
    }

    [Fact]
    public async Task Them_BanDocKhongTaiKhoan_BoQua()
    {
        await ThemAsync(null);

        await using var scope = Host.NewScope();
        Assert.Equal(0, await Db(scope).ThongBaos.CountAsync());
    }

    [Fact]
    public async Task ListMine_ChiCuaMinh_PhanTrang_DemChuaDocTrenToanBo()
    {
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        var b = await TaoBanDocAsync(coTaiKhoan: true);
        await ThemAsync(a.MaNguoiDung, 3);
        await ThemAsync(b.MaNguoiDung, 2);

        DangNhapBanDoc(a);
        await using var scope = Host.NewScope();
        var ds = await Service<INotificationService>(scope).ListMineAsync(new PagingQuery { PageSize = 2 });

        Assert.Equal(2, ds.Items.Count);
        Assert.Equal(3, ds.TotalItems);
        Assert.Equal(3, ds.SoChuaDoc);
    }

    [Fact]
    public async Task MarkRead_GiamSoChuaDoc()
    {
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        await ThemAsync(a.MaNguoiDung, 2);
        var id = await IdDauTienAsync(a.MaNguoiDung!.Value);

        DangNhapBanDoc(a);
        await using var scope = Host.NewScope();
        var service = Service<INotificationService>(scope);
        await service.MarkReadAsync(id);

        Assert.Equal(1, (await service.ListMineAsync(new PagingQuery())).SoChuaDoc);
    }

    [Fact]
    public async Task MarkRead_CuaNguoiKhac_403()
    {
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        var b = await TaoBanDocAsync(coTaiKhoan: true);
        await ThemAsync(a.MaNguoiDung);
        var id = await IdDauTienAsync(a.MaNguoiDung!.Value);

        DangNhapBanDoc(b);
        await using var scope = Host.NewScope();

        await Assert.ThrowsAsync<ForbiddenException>(() => Service<INotificationService>(scope).MarkReadAsync(id));
    }

    [Fact]
    public async Task MarkRead_KhongTonTai_404()
    {
        var a = await TaoBanDocAsync(coTaiKhoan: true);

        DangNhapBanDoc(a);
        await using var scope = Host.NewScope();

        await Assert.ThrowsAsync<NotFoundException>(() => Service<INotificationService>(scope).MarkReadAsync(999));
    }

    [Fact]
    public async Task MarkAllRead_ChiAnhHuongNguoiHienTai()
    {
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        var b = await TaoBanDocAsync(coTaiKhoan: true);
        await ThemAsync(a.MaNguoiDung, 2);
        await ThemAsync(b.MaNguoiDung, 2);

        DangNhapBanDoc(a);
        await using (var scope = Host.NewScope()) await Service<INotificationService>(scope).MarkAllReadAsync();

        await using var kiemTra = Host.NewScope();
        var db = Db(kiemTra);
        Assert.Equal(0, await db.ThongBaos.CountAsync(t => t.MaNguoiDung == a.MaNguoiDung && !t.DaDoc));
        Assert.Equal(2, await db.ThongBaos.CountAsync(t => t.MaNguoiDung == b.MaNguoiDung && !t.DaDoc));
    }
}

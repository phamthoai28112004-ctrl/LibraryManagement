using Library.Application.Common;
using Library.Application.Features.Fees;
using Library.Application.Features.Loans;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Loans;

/// <summary>GET /api/me/loans, /api/me/history, /api/me/fees.</summary>
public class MyLoansTests : LoanTestBase
{
    private async Task<T> GoiAsync<T>(Func<ILoanService, Task<T>> goi)
    {
        await using var scope = Host.NewScope();
        return await goi(Service<ILoanService>(scope));
    }

    private async Task DanhDauDaTraAsync(int maChiTiet, TrangThaiChiTietMuon trangThai = TrangThaiChiTietMuon.DaTra)
    {
        await using var scope = Host.NewScope();
        var db = Db(scope);
        var chiTiet = await db.ChiTietPhieuMuons.SingleAsync(c => c.MaChiTiet == maChiTiet);
        chiTiet.TrangThai = trangThai;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Loans_con_han_gia_han_duoc()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        DangNhapBanDoc(doc);

        var cuon = Assert.Single(await GoiAsync(s => s.ListMyLoansAsync()));

        Assert.True(cuon.CoTheGiaHan);
        Assert.Null(cuon.LyDoKhongGiaHan);
        Assert.Equal(0, cuon.SoNgayTre);
    }

    [Fact]
    public async Task Loans_qua_han_khong_gia_han_duoc_va_co_so_ngay_tre()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-3), TrangThaiChiTietMuon.QuaHan);
        DangNhapBanDoc(doc);

        var cuon = Assert.Single(await GoiAsync(s => s.ListMyLoansAsync()));

        Assert.False(cuon.CoTheGiaHan);
        Assert.Contains("quá hạn", cuon.LyDoKhongGiaHan);
        Assert.Equal(3, cuon.SoNgayTre);
    }

    [Fact]
    public async Task Loans_het_luot_gia_han()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5), soLanGiaHan: 1);
        DangNhapBanDoc(doc);

        var cuon = Assert.Single(await GoiAsync(s => s.ListMyLoansAsync()));

        Assert.False(cuon.CoTheGiaHan);
        Assert.Contains("hết lượt", cuon.LyDoKhongGiaHan);
    }

    [Fact]
    public async Task Loans_co_nguoi_cho_khong_gia_han_duoc()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var khac = await TaoBanDocAsync();
        var (maDauSach, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        await GhiDatTruocAsync(khac, maDauSach);
        DangNhapBanDoc(doc);

        var cuon = Assert.Single(await GoiAsync(s => s.ListMyLoansAsync()));

        Assert.False(cuon.CoTheGiaHan);
        Assert.Contains("đặt trước", cuon.LyDoKhongGiaHan);
    }

    [Fact]
    public async Task Loans_chi_tra_sach_dang_muon_cua_chinh_minh_va_han_gan_nhat_truoc()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var khac = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync(soBan: 4);
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(9));
        await GhiDangMuonAsync(doc, ma[1], Today.AddDays(2));
        await GhiDangMuonAsync(khac, ma[2], Today.AddDays(1));
        await DanhDauDaTraAsync(await GhiDangMuonAsync(doc, ma[3], Today.AddDays(1)));
        DangNhapBanDoc(doc);

        var ds = await GoiAsync(s => s.ListMyLoansAsync());

        Assert.Equal([ma[1], ma[0]], ds.Select(x => x.MaCaBiet));
    }

    [Fact]
    public async Task History_gom_da_tra_va_mat_khong_gom_dang_muon_cua_nguoi_khac()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var khac = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync(soBan: 4);
        await DanhDauDaTraAsync(await GhiDangMuonAsync(doc, ma[0], Today));
        await DanhDauDaTraAsync(await GhiDangMuonAsync(doc, ma[1], Today), TrangThaiChiTietMuon.Mat);
        await GhiDangMuonAsync(doc, ma[2], Today);
        await DanhDauDaTraAsync(await GhiDangMuonAsync(khac, ma[3], Today));
        DangNhapBanDoc(doc);

        var trang = await GoiAsync(s => s.ListMyHistoryAsync(new PagingQuery()));

        Assert.Equal(2, trang.TotalItems);
        Assert.Equal([ma[0], ma[1]], trang.Items.Select(x => x.MaCaBiet).Order());
    }

    [Fact]
    public async Task Fees_chi_tra_phi_cua_chinh_minh()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var khac = await TaoBanDocAsync(coTaiKhoan: true);
        await GhiPhiAsync(doc, 2_000);
        await GhiPhiAsync(doc, 4_000, TrangThaiPhi.DaThanhToan);
        await GhiPhiAsync(khac, 9_000);
        DangNhapBanDoc(doc);

        await using var scope = Host.NewScope();
        var trang = await Service<IFeeService>(scope).ListMineAsync(new PagingQuery());

        Assert.Equal(2, trang.TotalItems);
        Assert.All(trang.Items, x => Assert.Equal(doc.MaBanDoc, x.MaBanDoc));
    }
}

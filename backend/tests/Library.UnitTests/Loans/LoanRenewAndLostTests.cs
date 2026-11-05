using System.Text.Json;
using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Loans;

public class LoanRenewAndLostTests : LoanTestBase
{
    private async Task<KetQuaGiaHanDto> GiaHanAsync(int maChiTiet)
    {
        await using var scope = Host.NewScope();
        return await Service<ILoanService>(scope).RenewAsync(maChiTiet);
    }

    // ---------- Gia hạn (QD04) ----------

    [Fact]
    public async Task Renew_ThanhCong_Cong7Ngay_GhiGiaHanVaNhatKy()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        var hanCu = Today.AddDays(4);
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], hanCu);
        DangNhapBanDoc(doc);

        var kq = await GiaHanAsync(maChiTiet);

        Assert.Equal(hanCu.AddDays(7), kq.HanTraMoi);
        Assert.Equal(1, kq.SoLanGiaHan);
        await using var scope = Host.NewScope();
        var db = Db(scope);
        var c = await db.ChiTietPhieuMuons.AsNoTracking().SingleAsync();
        Assert.Equal(hanCu.AddDays(7), c.HanTra);
        Assert.Equal(1, c.SoLanGiaHan);
        var gh = await db.GiaHans.AsNoTracking().SingleAsync();
        Assert.Equal(hanCu, gh.HanTraCu);
        Assert.Equal(hanCu.AddDays(7), gh.HanTraMoi);
        Assert.Equal(doc.MaNguoiDung, gh.MaNguoiThucHien);
        var nhatKy = await db.NhatKys.AsNoTracking().SingleAsync(x => x.HanhDong == "GiaHan");
        Assert.Equal(doc.MaNguoiDung, nhatKy.MaNguoiDung);
    }

    [Fact]
    public async Task Renew_HanTraDungHomNay_VanDuocGiaHan()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today);

        Assert.Equal(Today.AddDays(7), (await GiaHanAsync(maChiTiet)).HanTraMoi);
    }

    [Theory]
    [InlineData(TrangThaiChiTietMuon.DangMuon)] // HanTra đã qua nhưng DailyJob chưa đánh dấu
    [InlineData(TrangThaiChiTietMuon.QuaHan)]
    public async Task Renew_QuaHan_Loi(TrangThaiChiTietMuon trangThai)
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-1), trangThai);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => GiaHanAsync(maChiTiet));

        Assert.Contains("quá hạn", ex.Message);
    }

    [Fact]
    public async Task Renew_HetLuot_Loi()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5), soLanGiaHan: 1);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => GiaHanAsync(maChiTiet));

        Assert.Contains("hết lượt", ex.Message);
    }

    [Fact]
    public async Task Renew_LanHaiBiChan_SauKhiDaGiaHanMotLan()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));

        await GiaHanAsync(maChiTiet);

        await Assert.ThrowsAsync<BusinessRuleException>(() => GiaHanAsync(maChiTiet));
    }

    [Fact]
    public async Task Renew_CoNguoiDatTruocDangCho_Loi_NhungDatTruocKhacTrangThaiThiKhong()
    {
        var doc = await TaoBanDocAsync();
        var cho = await TaoBanDocAsync();
        var (maDauSach, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        await GhiDatTruocAsync(cho, maDauSach, TrangThaiDatTruoc.DaHuy);
        await GhiDatTruocAsync(cho, maDauSach, TrangThaiDatTruoc.HetHan);
        Assert.Equal(Today.AddDays(12), (await GiaHanAsync(maChiTiet)).HanTraMoi); // chỉ DangCho mới chặn

        var (maDauSach2, ma2) = await TaoSachAsync();
        var maChiTiet2 = await GhiDangMuonAsync(doc, ma2[0], Today.AddDays(5));
        await GhiDatTruocAsync(cho, maDauSach2);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => GiaHanAsync(maChiTiet2));
        Assert.Contains("đặt trước", ex.Message);
    }

    [Fact]
    public async Task Renew_SachCuaNguoiKhac_403_ChuaDoiGi()
    {
        var chu = await TaoBanDocAsync(coTaiKhoan: true);
        var khac = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        var hanCu = Today.AddDays(5);
        var maChiTiet = await GhiDangMuonAsync(chu, ma[0], hanCu);
        DangNhapBanDoc(khac);

        await Assert.ThrowsAsync<ForbiddenException>(() => GiaHanAsync(maChiTiet));

        await using var scope = Host.NewScope();
        var db = Db(scope);
        Assert.Equal(hanCu, (await db.ChiTietPhieuMuons.AsNoTracking().SingleAsync()).HanTra);
        Assert.Equal(0, await db.GiaHans.CountAsync());
    }

    [Fact]
    public async Task Renew_BanDocKhongCoTaiKhoanLienKet_403()
    {
        var chu = await TaoBanDocAsync(coTaiKhoan: false);
        var nguoiLa = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(chu, ma[0], Today.AddDays(5));
        DangNhapBanDoc(nguoiLa);

        await Assert.ThrowsAsync<ForbiddenException>(() => GiaHanAsync(maChiTiet));
    }

    [Fact]
    public async Task Renew_ThuThuGiaHanDuocSachCuaBatKyAi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        DangNhapThuThu();

        Assert.Equal(Today.AddDays(12), (await GiaHanAsync(maChiTiet)).HanTraMoi);
        await using var scope = Host.NewScope();
        Assert.Equal(ThuThuId, (await Db(scope).GiaHans.AsNoTracking().SingleAsync()).MaNguoiThucHien);
    }

    [Fact]
    public async Task Renew_SachDaTraHoacMat_Loi_KhongCoThi404()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        var daTra = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5), TrangThaiChiTietMuon.DaTra);
        var mat = await GhiDangMuonAsync(doc, ma[1], Today.AddDays(5), TrangThaiChiTietMuon.Mat);

        await Assert.ThrowsAsync<BusinessRuleException>(() => GiaHanAsync(daTra));
        await Assert.ThrowsAsync<BusinessRuleException>(() => GiaHanAsync(mat));
        await Assert.ThrowsAsync<NotFoundException>(() => GiaHanAsync(99999));
    }

    [Fact]
    public async Task Renew_SoNgayVaSoLanLayTuCauHinh()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        await using (var scope = Host.NewScope())
        {
            DangNhapAdmin();
            var cauHinh = Service<Library.Application.Features.Admin.ICauHinhService>(scope);
            await cauHinh.CapNhatQuyDinhAsync((await cauHinh.LayQuyDinhAsync()) with { SoNgayGiaHan = 10, SoLanGiaHanToiDa = 2 });
        }
        DangNhapThuThu();

        Assert.Equal(Today.AddDays(15), (await GiaHanAsync(maChiTiet)).HanTraMoi);
        Assert.Equal(Today.AddDays(25), (await GiaHanAsync(maChiTiet)).HanTraMoi);
        await Assert.ThrowsAsync<BusinessRuleException>(() => GiaHanAsync(maChiTiet));
    }

    // ---------- Báo mất (QD06) ----------

    private async Task<KetQuaBaoMatDto> BaoMatAsync(int maChiTiet)
    {
        await using var scope = Host.NewScope();
        return await Service<ILoanService>(scope).ReportLostAsync(maChiTiet);
    }

    [Fact]
    public async Task BaoMat_DungHan_MotKhoanPhiMatSachBang100PhanTramGiaBia()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(giaBia: 120_000);
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(3));

        var kq = await BaoMatAsync(maChiTiet);

        Assert.Equal(120_000, kq.PhiMatSach);
        Assert.Equal(0, kq.PhiTreHan);
        Assert.Equal(120_000, kq.TongPhi);
        Assert.Equal(TrangThaiBanSao.Mat, (await DocBanSaoAsync(ma[0])).TrangThai);

        await using var scope = Host.NewScope();
        var db = Db(scope);
        var phi = await db.KhoanPhis.AsNoTracking().SingleAsync();
        Assert.Equal(LoaiPhi.MatSach, phi.LoaiPhi);
        Assert.Equal(120_000, phi.SoTien);
        Assert.Equal(doc.MaBanDoc, phi.MaBanDoc);
        var c = await db.ChiTietPhieuMuons.AsNoTracking().Include(x => x.PhieuMuon).SingleAsync();
        Assert.Equal(TrangThaiChiTietMuon.Mat, c.TrangThai);
        Assert.Equal(TrangThaiPhieuMuon.DaTraHet, c.PhieuMuon.TrangThai);
        var nhatKy = await db.NhatKys.AsNoTracking().SingleAsync(x => x.HanhDong == "BaoMat");
        using var json = JsonDocument.Parse(nhatKy.ChiTiet!);
        Assert.Equal(120_000, json.RootElement.GetProperty("phiMatSach").GetDecimal());
    }

    [Fact]
    public async Task BaoMat_DaTre_HaiKhoanPhiRieng_PhiTreTinhDenNgayBaoMat()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(giaBia: 100_000);
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-10), TrangThaiChiTietMuon.QuaHan);

        var kq = await BaoMatAsync(maChiTiet);

        Assert.Equal(10, kq.SoNgayTre);
        Assert.Equal(100_000, kq.PhiMatSach);
        Assert.Equal(20_000, kq.PhiTreHan);
        Assert.Equal(120_000, kq.TongPhi);
        await using var scope = Host.NewScope();
        var phis = await Db(scope).KhoanPhis.AsNoTracking().ToListAsync();
        Assert.Equal(2, phis.Count);
        Assert.Equal(100_000, phis.Single(f => f.LoaiPhi == LoaiPhi.MatSach).SoTien);
        Assert.Equal(20_000, phis.Single(f => f.LoaiPhi == LoaiPhi.TreHan).SoTien);
        Assert.All(phis, f => Assert.Equal(TrangThaiPhi.ChuaThanhToan, f.TrangThai));
    }

    [Fact]
    public async Task BaoMat_PhiTreKhongVuotGiaBia()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(giaBia: 50_000);
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-90), TrangThaiChiTietMuon.QuaHan);

        var kq = await BaoMatAsync(maChiTiet);

        Assert.Equal(50_000, kq.PhiTreHan);
    }

    [Fact]
    public async Task BaoMat_PhieuConCuonKhac_ChuaDaTraHet()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        var c1 = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        int maPhieu;
        await using (var scope = Host.NewScope())
            maPhieu = await Db(scope).ChiTietPhieuMuons.Where(c => c.MaChiTiet == c1).Select(c => c.MaPhieuMuon).SingleAsync();
        await GhiDangMuonAsync(doc, ma[1], Today.AddDays(5), maPhieuMuon: maPhieu);

        await BaoMatAsync(c1);

        await using var scope2 = Host.NewScope();
        Assert.Equal(TrangThaiPhieuMuon.DangMuon, (await Db(scope2).PhieuMuons.AsNoTracking().SingleAsync()).TrangThai);
    }

    [Fact]
    public async Task BaoMat_LanHai_DaTraHoacKhongCo_Loi()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        var mat = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        var daTra = await GhiDangMuonAsync(doc, ma[1], Today.AddDays(5), TrangThaiChiTietMuon.DaTra);
        await BaoMatAsync(mat);

        await Assert.ThrowsAsync<BusinessRuleException>(() => BaoMatAsync(mat));
        await Assert.ThrowsAsync<BusinessRuleException>(() => BaoMatAsync(daTra));
        await Assert.ThrowsAsync<NotFoundException>(() => BaoMatAsync(99999));
        await using var scope = Host.NewScope();
        Assert.Equal(1, await Db(scope).KhoanPhis.CountAsync()); // chỉ lần đầu sinh phí
    }

    [Fact]
    public async Task BaoMat_XongBanDocBiChanMuonVi_NoPhi()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        await BaoMatAsync(maChiTiet);

        await using var scope = Host.NewScope();
        var r = await Service<ILoanService>(scope).CheckEligibilityAsync(doc.SoThe);

        Assert.False(r.Eligible);
        Assert.Contains(r.Reasons, s => s.Contains("nợ phí"));
        Assert.Equal(0, r.SoCuonDangMuon); // cuốn đã mất không còn tính là đang mượn
    }
}

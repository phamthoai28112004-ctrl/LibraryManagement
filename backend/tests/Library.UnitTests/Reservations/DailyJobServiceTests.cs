using Library.Application.Features.Admin;
using Library.Application.Features.BorrowRequests;
using Library.Application.Features.BorrowRequests.Dtos;
using Library.Domain.Enums;
using Library.Infrastructure.BackgroundJobs;
using Library.UnitTests.Loans;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Reservations;

public class DailyJobServiceTests : LoanTestBase
{
    private async Task<bool> ChayAsync()
    {
        await using var scope = Host.NewScope();
        return await Service<DailyJobService>(scope).RunOnceAsync();
    }

    private async Task<int> DemThongBaoAsync(int? maNguoiDung = null)
    {
        await using var scope = Host.NewScope();
        return await Db(scope).ThongBaos.CountAsync(t => maNguoiDung == null || t.MaNguoiDung == maNguoiDung);
    }

    private async Task<TrangThaiChiTietMuon> TrangThaiChiTietAsync(int maChiTiet)
    {
        await using var scope = Host.NewScope();
        return await Db(scope).ChiTietPhieuMuons.AsNoTracking().Where(c => c.MaChiTiet == maChiTiet).Select(c => c.TrangThai).SingleAsync();
    }

    [Fact]
    public async Task DanhDauQuaHan_ChuyenTrangThai_VaThongBao()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        var chiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-1));

        Assert.True(await ChayAsync());

        Assert.Equal(TrangThaiChiTietMuon.QuaHan, await TrangThaiChiTietAsync(chiTiet));
        Assert.Equal(1, await DemThongBaoAsync(doc.MaNguoiDung));
    }

    [Fact]
    public async Task DanhDauQuaHan_ConHanHoacDungHomNay_KhongDoi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync(soBan: 2);
        var dungHan = await GhiDangMuonAsync(doc, ma[0], Today);
        var conHan = await GhiDangMuonAsync(doc, ma[1], Today.AddDays(5));

        await ChayAsync();

        Assert.Equal(TrangThaiChiTietMuon.DangMuon, await TrangThaiChiTietAsync(dungHan));
        Assert.Equal(TrangThaiChiTietMuon.DangMuon, await TrangThaiChiTietAsync(conHan));
        Assert.Equal(0, await DemThongBaoAsync());
    }

    [Fact]
    public async Task DanhDauQuaHan_BanDocKhongTaiKhoan_KhongTaoThongBao()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        var chiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-3));

        await ChayAsync();

        Assert.Equal(TrangThaiChiTietMuon.QuaHan, await TrangThaiChiTietAsync(chiTiet));
        Assert.Equal(0, await DemThongBaoAsync());
    }

    [Fact]
    public async Task NhacSapDenHan_ChiCuonHanTraSau2Ngay()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync(soBan: 3);
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(2));
        await GhiDangMuonAsync(doc, ma[1], Today.AddDays(1));
        await GhiDangMuonAsync(doc, ma[2], Today.AddDays(3));

        await ChayAsync();

        await using var scope = Host.NewScope();
        var tb = await Db(scope).ThongBaos.AsNoTracking().SingleAsync();
        Assert.Equal(doc.MaNguoiDung, tb.MaNguoiDung);
        Assert.Contains(Today.AddDays(2).ToString("dd/MM/yyyy"), tb.NoiDung);
    }

    [Fact]
    public async Task HuyYeuCauQuaHanNhan_ChuyenChoNguoiDatTruoc()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var cho = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        int maYeuCau;
        DangNhapBanDoc(doc);
        await using (var scope = Host.NewScope())
            maYeuCau = (await Service<IBorrowRequestService>(scope).CreateAsync(new TaoYeuCauMuonRequest(maDauSach))).MaYeuCau;
        await GhiDatTruocAsync(cho, maDauSach);
        Host.Clock.UtcNow = Host.Clock.UtcNow.AddDays(3);

        await ChayAsync();

        await using var kiemTra = Host.NewScope();
        var db = Db(kiemTra);
        Assert.Equal(TrangThaiYeuCauMuon.HetHan, (await db.YeuCauMuons.AsNoTracking().SingleAsync(y => y.MaYeuCau == maYeuCau)).TrangThai);
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, (await db.DatTruocs.AsNoTracking().SingleAsync()).TrangThai);
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task HetHanGiu_ChuyenNguoiKeTiep_NguoiMoiKhongBiHetHanNgay()
    {
        var doc1 = await TaoBanDocAsync(coTaiKhoan: true);
        var doc2 = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var bayGio = Host.Clock.UtcNow;
        var giu = await GhiDatTruocAsync(doc1, maDauSach, TrangThaiDatTruoc.DangGiuSach, bayGio.AddDays(-2), ma[0]);
        var cho = await GhiDatTruocAsync(doc2, maDauSach, ngayDat: bayGio.AddDays(-1));
        Host.Clock.UtcNow = bayGio.AddDays(4);

        await ChayAsync();

        await using var scope = Host.NewScope();
        var db = Db(scope);
        Assert.Equal(TrangThaiDatTruoc.HetHan, (await db.DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == giu)).TrangThai);
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, (await db.DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == cho)).TrangThai);
    }

    [Fact]
    public async Task GhiNgayChay_SauKhiChay()
    {
        await ChayAsync();

        await using var scope = Host.NewScope();
        var giaTri = await Service<ICauHinhService>(scope).LayGiaTriAsync(CauHinhKeys.NgayChayTacVuNen);
        Assert.Equal(Today.ToString("yyyy-MM-dd"), giaTri);
    }

    [Fact]
    public async Task Chay2LanCungNgay_LanSauBoQua_KhongTaoThongBaoTrung()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync(soBan: 2);
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-1));
        await GhiDangMuonAsync(doc, ma[1], Today.AddDays(2));

        Assert.True(await ChayAsync());
        var sauLan1 = await DemThongBaoAsync();
        Assert.False(await ChayAsync());

        Assert.Equal(2, sauLan1);
        Assert.Equal(sauLan1, await DemThongBaoAsync());
    }

    [Fact]
    public async Task SangNgayMoi_ChayLai_KhongThongBaoLaiCuonDaQuaHan()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-1));
        await ChayAsync();

        Host.Clock.UtcNow = Host.Clock.UtcNow.AddDays(1);

        Assert.True(await ChayAsync());
        Assert.Equal(1, await DemThongBaoAsync());
    }

    [Theory]
    [InlineData("2026-11-09T10:00:00", "2026-11-09T17:05:00")] // 17h VN → 00:05 VN hôm sau
    [InlineData("2026-11-09T17:00:00", "2026-11-09T17:05:00")] // 00:00 VN → 00:05 VN cùng ngày
    [InlineData("2026-11-09T17:05:00", "2026-11-10T17:05:00")] // đúng 00:05 VN → ngày kế tiếp
    public void ThoiGianDenLanChayTiepTheo_Dung005GioVietNam(string utc, string mongDoi)
    {
        var bayGio = DateTime.Parse(utc);

        Assert.Equal(DateTime.Parse(mongDoi), bayGio + DailyJobService.ThoiGianDenLanChayTiepTheo(bayGio));
    }
}

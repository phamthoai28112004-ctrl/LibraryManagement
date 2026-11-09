using Library.Application.Common;
using Library.Application.Features.BorrowRequests;
using Library.Application.Features.BorrowRequests.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.UnitTests.Loans;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Reservations;

public class BorrowRequestServiceTests : LoanTestBase
{
    private async Task<YeuCauMuonDto> YeuCauAsync(Doc doc, int maDauSach)
    {
        DangNhapBanDoc(doc);
        await using var scope = Host.NewScope();
        return await Service<IBorrowRequestService>(scope).CreateAsync(new TaoYeuCauMuonRequest(maDauSach));
    }

    private async Task<YeuCauMuon> DocYeuCauAsync(int maYeuCau)
    {
        await using var scope = Host.NewScope();
        return await Db(scope).YeuCauMuons.AsNoTracking().SingleAsync(y => y.MaYeuCau == maYeuCau);
    }

    private async Task<int> GiaoSachAsync(int maYeuCau)
    {
        DangNhapThuThu();
        await using var scope = Host.NewScope();
        return (await Service<IBorrowRequestService>(scope).FulfillAsync(maYeuCau)).MaPhieuMuon;
    }

    private async Task HuyAsync(int maYeuCau)
    {
        await using var scope = Host.NewScope();
        await Service<IBorrowRequestService>(scope).CancelAsync(maYeuCau);
    }

    private async Task<int> XuLyQuaHanAsync()
    {
        await using var scope = Host.NewScope();
        return await Service<IBorrowRequestService>(scope).XuLyQuaHanNhanAsync();
    }

    [Fact]
    public async Task Create_ThanhCong_GiuMotBan_HanNhanTheoQuyDinh()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync(soBan: 2);

        var r = await YeuCauAsync(doc, maDauSach);

        Assert.Equal(TrangThaiYeuCauMuon.ChoNhan, r.TrangThai);
        Assert.Equal(ma[0], r.MaCaBiet);
        Assert.Equal(Host.Clock.UtcNow.AddDays(2), r.HanNhan);
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[1])).TrangThai);
    }

    [Fact]
    public async Task Create_HetBanSanSang_BiTuChoi()
    {
        var nguoiMuon = await TaoBanDocAsync();
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(nguoiMuon, ma[0], Today.AddDays(5));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => YeuCauAsync(doc, maDauSach));

        Assert.Contains("hết bản", ex.Message);
    }

    [Fact]
    public async Task Create_ThangThaiTheKhongHopLe_BaoLyDoQD08()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true, trangThai: TrangThaiThe.BiKhoa, lyDoKhoa: "Vi phạm");
        var (maDauSach, _) = await TaoSachAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => YeuCauAsync(doc, maDauSach));

        Assert.Contains(ex.Errors, e => e.Contains("khóa"));
    }

    [Fact]
    public async Task Create_NoPhi_BiTuChoi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        await GhiPhiAsync(doc, 12_000);
        var (maDauSach, _) = await TaoSachAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => YeuCauAsync(doc, maDauSach));

        Assert.Contains(ex.Errors, e => e.Contains("nợ phí"));
    }

    [Fact]
    public async Task Create_TinhCaYeuCauDangChoVaoSoCuon()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        for (var i = 0; i < 3; i++)
        {
            var (_, ma) = await TaoSachAsync();
            await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        }
        for (var i = 0; i < 2; i++)
        {
            var (dau, _) = await TaoSachAsync();
            await YeuCauAsync(doc, dau);
        }
        var (dauThu6, maThu6) = await TaoSachAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => YeuCauAsync(doc, dauThu6));

        Assert.Contains(ex.Errors, e => e.Contains("yêu cầu chờ nhận"));
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(maThu6[0])).TrangThai);
    }

    [Fact]
    public async Task Fulfill_LapPhieuTrucTuyen_YeuCauDaNhan_NhatKy()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);

        var maPhieu = await GiaoSachAsync(yc.MaYeuCau);

        var daNhan = await DocYeuCauAsync(yc.MaYeuCau);
        Assert.Equal(TrangThaiYeuCauMuon.DaNhan, daNhan.TrangThai);
        Assert.Equal(maPhieu, daNhan.MaPhieuMuon);
        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma[0])).TrangThai);

        await using var scope = Host.NewScope();
        var db = Db(scope);
        var phieu = await db.PhieuMuons.AsNoTracking().Include(p => p.ChiTiets).SingleAsync(p => p.MaPhieuMuon == maPhieu);
        Assert.Equal(NguonPhieuMuon.TrucTuyen, phieu.Nguon);
        Assert.Equal(ThuThuId, phieu.MaThuThu);
        Assert.Equal(doc.MaThe, phieu.MaThe);
        Assert.Equal(Today.AddDays(14), Assert.Single(phieu.ChiTiets).HanTra);
        Assert.True(await db.NhatKys.AnyAsync(n => n.HanhDong == "LapPhieuMuon" && n.MaDoiTuong == maPhieu.ToString()));
    }

    [Fact]
    public async Task Fulfill_BanDocPhatSinhNoPhi_BiTuChoi_VanChoNhan()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);
        await GhiPhiAsync(doc, 12_000);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => GiaoSachAsync(yc.MaYeuCau));

        Assert.Contains(ex.Errors, e => e.Contains("nợ phí"));
        Assert.Equal(TrangThaiYeuCauMuon.ChoNhan, (await DocYeuCauAsync(yc.MaYeuCau)).TrangThai);
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task Fulfill_YeuCauDaKetThuc_BiTuChoi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, _) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);
        await GiaoSachAsync(yc.MaYeuCau);

        await Assert.ThrowsAsync<BusinessRuleException>(() => GiaoSachAsync(yc.MaYeuCau));
    }

    [Fact]
    public async Task Cancel_ChuYeuCau_DaHuy_BanSaoSanSang()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);

        await HuyAsync(yc.MaYeuCau);

        Assert.Equal(TrangThaiYeuCauMuon.DaHuy, (await DocYeuCauAsync(yc.MaYeuCau)).TrangThai);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task Cancel_CoNguoiDatTruoc_ChuyenChoHo()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var cho = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);
        var dat = await GhiDatTruocAsync(cho, maDauSach);

        DangNhapThuThu();
        await HuyAsync(yc.MaYeuCau);

        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
        await using var scope = Host.NewScope();
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, (await Db(scope).DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == dat)).TrangThai);
    }

    [Fact]
    public async Task Cancel_CuaNguoiKhac_403()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var khac = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, _) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);

        DangNhapBanDoc(khac);

        await Assert.ThrowsAsync<ForbiddenException>(() => HuyAsync(yc.MaYeuCau));
    }

    [Fact]
    public async Task QuaHanNhan_HetHan_BanSaoVeSanSang()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);
        Host.Clock.UtcNow = Host.Clock.UtcNow.AddDays(3);

        Assert.Equal(1, await XuLyQuaHanAsync());

        Assert.Equal(TrangThaiYeuCauMuon.HetHan, (await DocYeuCauAsync(yc.MaYeuCau)).TrangThai);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task QuaHanNhan_ChuaDenHan_KhongDoi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, _) = await TaoSachAsync();
        var yc = await YeuCauAsync(doc, maDauSach);

        Assert.Equal(0, await XuLyQuaHanAsync());

        Assert.Equal(TrangThaiYeuCauMuon.ChoNhan, (await DocYeuCauAsync(yc.MaYeuCau)).TrangThai);
    }

    [Fact]
    public async Task ListMine_ChiThayYeuCauCuaMinh()
    {
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        var b = await TaoBanDocAsync(coTaiKhoan: true);
        var (dauA, _) = await TaoSachAsync();
        var (dauB, _) = await TaoSachAsync();
        var ycA = await YeuCauAsync(a, dauA);
        await YeuCauAsync(b, dauB);

        DangNhapBanDoc(a);
        await using var scope = Host.NewScope();
        var ds = await Service<IBorrowRequestService>(scope).ListMineAsync(new PagingQuery());

        Assert.Equal(ycA.MaYeuCau, Assert.Single(ds.Items).MaYeuCau);
    }
}

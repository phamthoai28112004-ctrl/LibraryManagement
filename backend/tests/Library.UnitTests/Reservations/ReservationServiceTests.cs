using Library.Application.Common;
using Library.Application.Features.Reservations;
using Library.Application.Features.Reservations.Dtos;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.UnitTests.Loans;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Reservations;

public class ReservationServiceTests : LoanTestBase
{
    private async Task<(Doc NguoiMuon, int MaDauSach, string MaCaBiet)> SachDangDuocMuonAsync()
    {
        var nguoiMuon = await TaoBanDocAsync();
        var (maDauSach, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(nguoiMuon, ma[0], Today.AddDays(5));
        return (nguoiMuon, maDauSach, ma[0]);
    }

    private async Task<KetQuaDatTruocDto> DatAsync(Doc doc, int maDauSach)
    {
        DangNhapBanDoc(doc);
        await using var scope = Host.NewScope();
        return await Service<IReservationService>(scope).CreateAsync(new TaoDatTruocRequest(maDauSach));
    }

    private async Task<TrangThaiDatTruoc> TrangThaiAsync(int maDatTruoc)
    {
        await using var scope = Host.NewScope();
        return await Db(scope).DatTruocs.AsNoTracking().Where(d => d.MaDatTruoc == maDatTruoc).Select(d => d.TrangThai).SingleAsync();
    }

    private async Task<int> XuLyHetHanAsync()
    {
        await using var scope = Host.NewScope();
        return await Service<IReservationService>(scope).XuLyHetHanGiuAsync();
    }

    [Fact]
    public async Task Create_ThanhCong_DangCho_ViTri1()
    {
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        var doc = await TaoBanDocAsync(coTaiKhoan: true);

        var r = await DatAsync(doc, maDauSach);

        Assert.Equal(1, r.ViTri);
        Assert.Equal(TrangThaiDatTruoc.DangCho, r.DatTruoc.TrangThai);
        Assert.Equal(doc.MaBanDoc, r.DatTruoc.MaBanDoc);
    }

    [Fact]
    public async Task Create_ConBanSanSang_BiTuChoi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, _) = await TaoSachAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => DatAsync(doc, maDauSach));

        Assert.Contains("sẵn sàng", ex.Message);
    }

    [Fact]
    public async Task Create_Vuot3DatTruocHoatDong_BiTuChoi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        for (var i = 0; i < 3; i++)
        {
            var (_, dau, _) = await SachDangDuocMuonAsync();
            await DatAsync(doc, dau);
        }
        var (_, dauThu4, _) = await SachDangDuocMuonAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => DatAsync(doc, dauThu4));

        Assert.Contains("3", ex.Message);
    }

    [Fact]
    public async Task Create_DatTruocDaKetThuc_KhongTinhVaoGioiHan()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        for (var i = 0; i < 3; i++)
        {
            var (_, dau, _) = await SachDangDuocMuonAsync();
            await GhiDatTruocAsync(doc, dau, TrangThaiDatTruoc.DaHuy);
        }
        var (_, dauMoi, _) = await SachDangDuocMuonAsync();

        var r = await DatAsync(doc, dauMoi);

        Assert.Equal(1, r.ViTri);
    }

    [Fact]
    public async Task Create_TrungDauSachDangHoatDong_BiTuChoi()
    {
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        await DatAsync(doc, maDauSach);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => DatAsync(doc, maDauSach));

        Assert.Contains("đã đặt trước", ex.Message);
    }

    [Fact]
    public async Task Create_DangMuonChinhDauSachDo_BiTuChoi()
    {
        var (nguoiMuon, maDauSach, _) = await SachDangDuocMuonAsync();
        var coTaiKhoan = await TaoBanDocAsync(coTaiKhoan: true);
        var (dau2, ma2) = await TaoSachAsync();
        await GhiDangMuonAsync(coTaiKhoan, ma2[0], Today.AddDays(5));
        Assert.NotEqual(nguoiMuon.MaBanDoc, coTaiKhoan.MaBanDoc);
        Assert.NotEqual(maDauSach, dau2);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => DatAsync(coTaiKhoan, dau2));

        Assert.Contains("đang mượn", ex.Message);
    }

    [Fact]
    public async Task Create_DauSachDaXoa_404()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        await using (var scope = Host.NewScope())
        {
            var db = Db(scope);
            (await db.DauSachs.SingleAsync(d => d.MaDauSach == maDauSach)).DaXoa = true;
            await db.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<NotFoundException>(() => DatAsync(doc, maDauSach));
    }

    [Fact]
    public async Task ViTri_DungThuTuNgayDat_KhongPhuThuocThuTuThem()
    {
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        var b = await TaoBanDocAsync(coTaiKhoan: true);
        var c = await TaoBanDocAsync(coTaiKhoan: true);
        var bayGio = Host.Clock.UtcNow;
        await GhiDatTruocAsync(a, maDauSach, ngayDat: bayGio.AddDays(-1));
        await GhiDatTruocAsync(b, maDauSach, ngayDat: bayGio.AddDays(-3));
        await GhiDatTruocAsync(c, maDauSach, ngayDat: bayGio.AddDays(-2));

        DangNhapThuThu();
        await using var scope = Host.NewScope();
        var ds = await Service<IReservationService>(scope).ListAsync(new ReservationListQuery { MaDauSach = maDauSach });

        Assert.Equal(1, ds.Items.Single(x => x.MaBanDoc == b.MaBanDoc).ViTri);
        Assert.Equal(2, ds.Items.Single(x => x.MaBanDoc == c.MaBanDoc).ViTri);
        Assert.Equal(3, ds.Items.Single(x => x.MaBanDoc == a.MaBanDoc).ViTri);
    }

    [Fact]
    public async Task ViTri_KhongTinhNguoiDaKetThuc_VaNullKhiKhongDangCho()
    {
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        var b = await TaoBanDocAsync(coTaiKhoan: true);
        var bayGio = Host.Clock.UtcNow;
        await GhiDatTruocAsync(a, maDauSach, TrangThaiDatTruoc.DaHuy, bayGio.AddDays(-3));
        await GhiDatTruocAsync(b, maDauSach, ngayDat: bayGio.AddDays(-1));

        DangNhapBanDoc(a);
        await using (var scope = Host.NewScope())
            Assert.Null(Assert.Single((await Service<IReservationService>(scope).ListMineAsync(new PagingQuery())).Items).ViTri);

        DangNhapBanDoc(b);
        await using (var scope = Host.NewScope())
            Assert.Equal(1, Assert.Single((await Service<IReservationService>(scope).ListMineAsync(new PagingQuery())).Items).ViTri);
    }

    [Fact]
    public async Task HetHanGiu_ChuyenNguoiKeTiep_ThongBaoChoNguoiMoi()
    {
        var doc1 = await TaoBanDocAsync(coTaiKhoan: true);
        var doc2 = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var bayGio = Host.Clock.UtcNow;
        var giu = await GhiDatTruocAsync(doc1, maDauSach, TrangThaiDatTruoc.DangGiuSach, bayGio.AddDays(-5), ma[0]);
        var cho = await GhiDatTruocAsync(doc2, maDauSach, ngayDat: bayGio.AddDays(-4));
        Host.Clock.UtcNow = bayGio.AddDays(4);

        Assert.Equal(1, await XuLyHetHanAsync());

        Assert.Equal(TrangThaiDatTruoc.HetHan, await TrangThaiAsync(giu));
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
        await using var scope = Host.NewScope();
        var db = Db(scope);
        var moi = await db.DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == cho);
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, moi.TrangThai);
        Assert.NotNull(moi.MaBanSaoGiu);
        Assert.Equal(Host.Clock.UtcNow.AddDays(3), moi.HanGiu);
        var tb = await db.ThongBaos.AsNoTracking().SingleAsync();
        Assert.Equal(doc2.MaNguoiDung, tb.MaNguoiDung);
    }

    [Fact]
    public async Task HetHanGiu_HangChoTrong_BanSaoSanSang()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var giu = await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[0]);
        Host.Clock.UtcNow = Host.Clock.UtcNow.AddDays(4);

        await XuLyHetHanAsync();

        Assert.Equal(TrangThaiDatTruoc.HetHan, await TrangThaiAsync(giu));
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task HetHanGiu_ChuaDenHan_KhongDoi()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var giu = await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[0]);

        Assert.Equal(0, await XuLyHetHanAsync());

        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, await TrangThaiAsync(giu));
    }

    [Fact]
    public async Task HetHanGiu_HaiBanCungDauSach_MoiBanSangMotNguoiKhacNhau()
    {
        var doc1 = await TaoBanDocAsync(coTaiKhoan: true);
        var doc2 = await TaoBanDocAsync(coTaiKhoan: true);
        var doc3 = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync(soBan: 2);
        var bayGio = Host.Clock.UtcNow;
        await GhiDatTruocAsync(doc1, maDauSach, TrangThaiDatTruoc.DangGiuSach, bayGio.AddDays(-5), ma[0]);
        await GhiDatTruocAsync(doc2, maDauSach, TrangThaiDatTruoc.DangGiuSach, bayGio.AddDays(-5), ma[1]);
        var ke = await GhiDatTruocAsync(doc3, maDauSach, ngayDat: bayGio.AddDays(-4));
        Host.Clock.UtcNow = bayGio.AddDays(4);

        Assert.Equal(2, await XuLyHetHanAsync());

        // Chỉ một người chờ: bản thứ nhất giữ cho họ, bản thứ hai phải về SanSang chứ không giữ trùng.
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, await TrangThaiAsync(ke));
        var trangThai = new[] { (await DocBanSaoAsync(ma[0])).TrangThai, (await DocBanSaoAsync(ma[1])).TrangThai };
        Assert.Contains(TrangThaiBanSao.DangGiu, trangThai);
        Assert.Contains(TrangThaiBanSao.SanSang, trangThai);
    }

    [Fact]
    public async Task Cancel_DangCho_DaHuy_KhongDungBanSao()
    {
        var (_, maDauSach, ma) = await SachDangDuocMuonAsync();
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var dat = await GhiDatTruocAsync(doc, maDauSach);

        DangNhapBanDoc(doc);
        await using (var scope = Host.NewScope()) await Service<IReservationService>(scope).CancelAsync(dat);

        Assert.Equal(TrangThaiDatTruoc.DaHuy, await TrangThaiAsync(dat));
        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma)).TrangThai);
    }

    [Fact]
    public async Task Cancel_DangGiu_ChuyenNguoiKeTiep()
    {
        var doc1 = await TaoBanDocAsync(coTaiKhoan: true);
        var doc2 = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var bayGio = Host.Clock.UtcNow;
        var giu = await GhiDatTruocAsync(doc1, maDauSach, TrangThaiDatTruoc.DangGiuSach, bayGio.AddDays(-2), ma[0]);
        var cho = await GhiDatTruocAsync(doc2, maDauSach, ngayDat: bayGio.AddDays(-1));

        DangNhapBanDoc(doc1);
        await using (var scope = Host.NewScope()) await Service<IReservationService>(scope).CancelAsync(giu);

        Assert.Equal(TrangThaiDatTruoc.DaHuy, await TrangThaiAsync(giu));
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, await TrangThaiAsync(cho));
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task Cancel_DangGiu_KhongAiCho_BanSaoSanSang()
    {
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        var giu = await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[0]);

        DangNhapThuThu();
        await using (var scope = Host.NewScope()) await Service<IReservationService>(scope).CancelAsync(giu);

        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task Cancel_CuaNguoiKhac_403()
    {
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        var chu = await TaoBanDocAsync(coTaiKhoan: true);
        var khac = await TaoBanDocAsync(coTaiKhoan: true);
        var dat = await GhiDatTruocAsync(chu, maDauSach);

        DangNhapBanDoc(khac);
        await using var scope = Host.NewScope();

        await Assert.ThrowsAsync<ForbiddenException>(() => Service<IReservationService>(scope).CancelAsync(dat));
    }

    [Fact]
    public async Task Cancel_DaKetThuc_BiTuChoi()
    {
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        var doc = await TaoBanDocAsync(coTaiKhoan: true);
        var dat = await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.HoanTat);

        DangNhapBanDoc(doc);
        await using var scope = Host.NewScope();

        await Assert.ThrowsAsync<BusinessRuleException>(() => Service<IReservationService>(scope).CancelAsync(dat));
    }

    [Fact]
    public async Task List_LocTheoTrangThai_PhanTrang()
    {
        var (_, maDauSach, _) = await SachDangDuocMuonAsync();
        var a = await TaoBanDocAsync(coTaiKhoan: true);
        var b = await TaoBanDocAsync(coTaiKhoan: true);
        await GhiDatTruocAsync(a, maDauSach);
        await GhiDatTruocAsync(b, maDauSach, TrangThaiDatTruoc.DaHuy);

        DangNhapThuThu();
        await using var scope = Host.NewScope();
        var ds = await Service<IReservationService>(scope).ListAsync(new ReservationListQuery { TrangThai = TrangThaiDatTruoc.DangCho });

        Assert.Equal(1, ds.TotalItems);
        Assert.Equal(a.MaBanDoc, ds.Items[0].MaBanDoc);
    }
}

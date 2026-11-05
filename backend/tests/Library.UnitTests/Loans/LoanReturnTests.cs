using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Loans;

public class LoanReturnTests : LoanTestBase
{
    private async Task<KetQuaTraSachDto> TraAsync(string ma, TinhTrangKhiTra tinhTrang = TinhTrangKhiTra.BinhThuong, int? phanTram = null)
    {
        await using var scope = Host.NewScope();
        return await Service<ILoanService>(scope).ReturnAsync(new TraSachRequest(ma, tinhTrang, phanTram));
    }

    [Fact]
    public async Task KhongCoNguoiCho_BanSaoVeSanSang_KhongPhi_PhieuDaTraHet()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        var maChiTiet = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));

        var kq = await TraAsync(ma[0]);

        Assert.Equal(0, kq.SoNgayTre);
        Assert.Equal(0, kq.PhiTreHan);
        Assert.False(kq.ChuyenChoDatTruoc);
        Assert.True(kq.PhieuDaTraHet);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);

        await using var scope = Host.NewScope();
        var db = Db(scope);
        var c = await db.ChiTietPhieuMuons.AsNoTracking().Include(x => x.PhieuMuon).SingleAsync(x => x.MaChiTiet == maChiTiet);
        Assert.Equal(TrangThaiChiTietMuon.DaTra, c.TrangThai);
        Assert.Equal(TinhTrangKhiTra.BinhThuong, c.TinhTrangKhiTra);
        Assert.Equal(ThuThuId, c.MaThuThuNhan);
        Assert.NotNull(c.NgayTra);
        Assert.Equal(TrangThaiPhieuMuon.DaTraHet, c.PhieuMuon.TrangThai);
        Assert.Empty(await db.KhoanPhis.ToListAsync());
        Assert.Equal(1, await db.NhatKys.CountAsync(x => x.HanhDong == "NhanTra"));
    }

    [Fact]
    public async Task CoNguoiCho_ChuyenChoNguoiDatSomNhat_DangGiu_ThongBao()
    {
        var nguoiMuon = await TaoBanDocAsync();
        var somNhat = await TaoBanDocAsync("Đặt sớm", coTaiKhoan: true);
        var muonHon = await TaoBanDocAsync("Đặt muộn", coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(nguoiMuon, ma[0], Today.AddDays(3));
        var datMuon = await GhiDatTruocAsync(muonHon, maDauSach, ngayDat: Host.Clock.UtcNow.AddHours(-1));
        var datSom = await GhiDatTruocAsync(somNhat, maDauSach, ngayDat: Host.Clock.UtcNow.AddHours(-5));

        var kq = await TraAsync(ma[0]);

        Assert.True(kq.ChuyenChoDatTruoc);
        var banSao = await DocBanSaoAsync(ma[0]);
        Assert.Equal(TrangThaiBanSao.DangGiu, banSao.TrangThai);

        await using var scope = Host.NewScope();
        var db = Db(scope);
        var dat = await db.DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == datSom);
        Assert.Equal(TrangThaiDatTruoc.DangGiuSach, dat.TrangThai);
        Assert.Equal(banSao.MaBanSao, dat.MaBanSaoGiu);
        Assert.Equal(Host.Clock.UtcNow.AddDays(3).Date, dat.HanGiu!.Value.Date); // SoNgayGiuDatTruoc = 3
        Assert.Equal(TrangThaiDatTruoc.DangCho, (await db.DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == datMuon)).TrangThai);

        var tb = await db.ThongBaos.AsNoTracking().SingleAsync();
        Assert.Equal(somNhat.MaNguoiDung, tb.MaNguoiDung);
        Assert.False(tb.DaDoc);
        Assert.Contains(Today.AddDays(3).ToString("dd/MM/yyyy"), tb.NoiDung);
    }

    [Fact]
    public async Task CoNguoiChoNhungKhongCoTaiKhoan_VanGiuSach_KhongTaoThongBao()
    {
        var nguoiMuon = await TaoBanDocAsync();
        var khongTk = await TaoBanDocAsync(coTaiKhoan: false);
        var (maDauSach, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(nguoiMuon, ma[0], Today.AddDays(3));
        await GhiDatTruocAsync(khongTk, maDauSach);

        var kq = await TraAsync(ma[0]);

        Assert.True(kq.ChuyenChoDatTruoc);
        await using var scope = Host.NewScope();
        Assert.Equal(0, await Db(scope).ThongBaos.CountAsync());
    }

    [Fact]
    public async Task DatTruocCuaDauSachKhac_KhongAnhHuong()
    {
        var nguoiMuon = await TaoBanDocAsync();
        var cho = await TaoBanDocAsync(coTaiKhoan: true);
        var (_, ma) = await TaoSachAsync();
        var (sachKhac, _) = await TaoSachAsync();
        await GhiDangMuonAsync(nguoiMuon, ma[0], Today.AddDays(3));
        await GhiDatTruocAsync(cho, sachKhac);

        var kq = await TraAsync(ma[0]);

        Assert.False(kq.ChuyenChoDatTruoc);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task HuHong_PhiHuHongTheoPhanTram_BanSaoHuHong_KhongChuyenChoNguoiDat()
    {
        var nguoiMuon = await TaoBanDocAsync();
        var cho = await TaoBanDocAsync(coTaiKhoan: true);
        var (maDauSach, ma) = await TaoSachAsync(giaBia: 150_000);
        await GhiDangMuonAsync(nguoiMuon, ma[0], Today.AddDays(3));
        var dat = await GhiDatTruocAsync(cho, maDauSach);

        var kq = await TraAsync(ma[0], TinhTrangKhiTra.HuHong, 30);

        Assert.Equal(45_000, kq.PhiHuHong);
        Assert.False(kq.ChuyenChoDatTruoc);
        Assert.Equal(TrangThaiBanSao.HuHong, (await DocBanSaoAsync(ma[0])).TrangThai);

        await using var scope = Host.NewScope();
        var db = Db(scope);
        var phi = await db.KhoanPhis.AsNoTracking().SingleAsync();
        Assert.Equal(LoaiPhi.HuHong, phi.LoaiPhi);
        Assert.Equal(45_000, phi.SoTien);
        Assert.Equal(nguoiMuon.MaBanDoc, phi.MaBanDoc);
        Assert.NotNull(phi.MaChiTiet);
        Assert.Equal(TrangThaiDatTruoc.DangCho, (await db.DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == dat)).TrangThai);
        Assert.Equal(0, await db.ThongBaos.CountAsync());
    }

    [Fact]
    public async Task HuHong_ThieuHoacSaiPhanTram_Loi_VaKhongGhiGi()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(3));

        await Assert.ThrowsAsync<BusinessRuleException>(() => TraAsync(ma[0], TinhTrangKhiTra.HuHong));
        await Assert.ThrowsAsync<BusinessRuleException>(() => TraAsync(ma[0], TinhTrangKhiTra.HuHong, 5));
        await Assert.ThrowsAsync<BusinessRuleException>(() => TraAsync(ma[0], TinhTrangKhiTra.HuHong, 101));

        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task TraTre_TaoKhoanPhiTreHan_TheoDonGia()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-6), TrangThaiChiTietMuon.QuaHan);

        var kq = await TraAsync(ma[0]);

        Assert.Equal(6, kq.SoNgayTre);
        Assert.Equal(12_000, kq.PhiTreHan);
        await using var scope = Host.NewScope();
        var phi = await Db(scope).KhoanPhis.AsNoTracking().SingleAsync();
        Assert.Equal(LoaiPhi.TreHan, phi.LoaiPhi);
        Assert.Equal(12_000, phi.SoTien);
        Assert.Equal(TrangThaiPhi.ChuaThanhToan, phi.TrangThai);
    }

    [Fact]
    public async Task TraTre_PhiKhongVuotGiaBia()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(giaBia: 50_000);
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-60), TrangThaiChiTietMuon.QuaHan);

        var kq = await TraAsync(ma[0]);

        Assert.Equal(60, kq.SoNgayTre);
        Assert.Equal(50_000, kq.PhiTreHan);
    }

    [Fact]
    public async Task TraTreVaHuHong_HaiKhoanPhiRieng()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(giaBia: 100_000);
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-2));

        var kq = await TraAsync(ma[0], TinhTrangKhiTra.HuHong, 50);

        Assert.Equal(4_000, kq.PhiTreHan);
        Assert.Equal(50_000, kq.PhiHuHong);
        await using var scope = Host.NewScope();
        var phis = await Db(scope).KhoanPhis.AsNoTracking().OrderBy(f => f.LoaiPhi).ToListAsync();
        Assert.Equal([LoaiPhi.TreHan, LoaiPhi.HuHong], phis.Select(f => f.LoaiPhi));
    }

    [Fact]
    public async Task CuonCuoi_PhieuDaTraHet_CuonDauThiChua()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        var c1 = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        int maPhieu;
        await using (var scope = Host.NewScope())
            maPhieu = await Db(scope).ChiTietPhieuMuons.Where(c => c.MaChiTiet == c1).Select(c => c.MaPhieuMuon).SingleAsync();
        await GhiDangMuonAsync(doc, ma[1], Today.AddDays(5), maPhieuMuon: maPhieu);

        var dau = await TraAsync(ma[0]);
        var cuoi = await TraAsync(ma[1]);

        Assert.False(dau.PhieuDaTraHet);
        Assert.True(cuoi.PhieuDaTraHet);
        await using var scope2 = Host.NewScope();
        Assert.Equal(TrangThaiPhieuMuon.DaTraHet, (await Db(scope2).PhieuMuons.AsNoTracking().SingleAsync()).TrangThai);
    }

    [Fact]
    public async Task PhieuConCuonQuaHan_ChuaDaTraHet()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        var c1 = await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        int maPhieu;
        await using (var scope = Host.NewScope())
            maPhieu = await Db(scope).ChiTietPhieuMuons.Where(c => c.MaChiTiet == c1).Select(c => c.MaPhieuMuon).SingleAsync();
        await GhiDangMuonAsync(doc, ma[1], Today.AddDays(-5), TrangThaiChiTietMuon.QuaHan, maPhieuMuon: maPhieu);

        Assert.False((await TraAsync(ma[0])).PhieuDaTraHet);
    }

    [Fact]
    public async Task BanSaoKhongDuocMuon_Loi_MaLa404()
    {
        var (_, ma) = await TaoSachAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => TraAsync(ma[0]));
        await Assert.ThrowsAsync<NotFoundException>(() => TraAsync("KHONGCO"));
    }

    [Fact]
    public async Task TraHaiLan_LanHaiLoi()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        await TraAsync(ma[0]);

        await Assert.ThrowsAsync<BusinessRuleException>(() => TraAsync(ma[0]));
    }

    [Theory]
    [InlineData(TinhTrangKhiTra.HuHong, null, false)]
    [InlineData(TinhTrangKhiTra.HuHong, 9, false)]
    [InlineData(TinhTrangKhiTra.HuHong, 101, false)]
    [InlineData(TinhTrangKhiTra.HuHong, 10, true)]
    [InlineData(TinhTrangKhiTra.HuHong, 100, true)]
    [InlineData(TinhTrangKhiTra.BinhThuong, null, true)]
    public async Task Validator_PhanTramBoiThuong(TinhTrangKhiTra tinhTrang, int? phanTram, bool hopLe)
    {
        await using var scope = Host.NewScope();
        var validator = scope.ServiceProvider.GetRequiredService<FluentValidation.IValidator<TraSachRequest>>();

        var kq = await validator.ValidateAsync(new TraSachRequest("CB000001", tinhTrang, phanTram));

        Assert.Equal(hopLe, kq.IsValid);
        if (!hopLe) Assert.All(kq.Errors, e => Assert.Equal("PhanTramBoiThuong", e.PropertyName));
    }

    [Fact]
    public async Task ReturnPreview_SoNgayTreVaPhiDuKien_KhongGhiGi()
    {
        var doc = await TaoBanDocAsync("Bạn đọc preview");
        var (_, ma) = await TaoSachAsync(giaBia: 80_000, ten: "Sách preview");
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-3), TrangThaiChiTietMuon.QuaHan);

        await using var scope = Host.NewScope();
        var pv = await Service<ILoanService>(scope).ReturnPreviewAsync(ma[0]);

        Assert.Equal(3, pv.SoNgayTre);
        Assert.Equal(6_000, pv.PhiTreHanDuKien);
        Assert.Equal("Sách preview", pv.TenSach);
        Assert.Equal("Bạn đọc preview", pv.BanDoc.HoTen);
        Assert.Equal(doc.SoThe, pv.SoThe);
        Assert.Equal(Today.AddDays(-3), pv.HanTra);
        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma[0])).TrangThai);
        Assert.Equal(0, await Db(scope).KhoanPhis.CountAsync());

        await Assert.ThrowsAsync<NotFoundException>(() => Service<ILoanService>(scope).ReturnPreviewAsync("KHONGCO"));
    }
}

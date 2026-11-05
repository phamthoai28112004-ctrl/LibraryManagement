using System.Text.Json;
using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Loans;

public class LoanCreateTests : LoanTestBase
{
    private async Task<PhieuMuonDto> MuonAsync(Doc doc, params string[] maCaBiet)
    {
        await using var scope = Host.NewScope();
        return await Service<ILoanService>(scope).CreateLoanAsync(new TaoPhieuMuonRequest(doc.SoThe, maCaBiet, null));
    }

    [Fact]
    public async Task ThanhCong_HanTra14Ngay_BanSaoDangMuon_GhiNhatKy()
    {
        var doc = await TaoBanDocAsync("Người mượn");
        var (_, ma) = await TaoSachAsync(2);

        await using var scope = Host.NewScope();
        var phieu = await Service<ILoanService>(scope).CreateLoanAsync(new TaoPhieuMuonRequest(doc.SoThe, [ma[0], ma[1]], "  ghi chú "));

        Assert.Equal(TrangThaiPhieuMuon.DangMuon, phieu.TrangThai);
        Assert.Equal(NguonPhieuMuon.TaiQuay, phieu.Nguon);
        Assert.Equal(ThuThuId, phieu.MaThuThu);
        Assert.Equal("ghi chú", phieu.GhiChu);
        Assert.Equal(doc.SoThe, phieu.SoThe);
        Assert.Equal("Người mượn", phieu.HoTenBanDoc);
        Assert.Equal(2, phieu.ChiTiets.Count);
        Assert.All(phieu.ChiTiets, c =>
        {
            Assert.Equal(Today.AddDays(14), c.HanTra);
            Assert.Equal(TrangThaiChiTietMuon.DangMuon, c.TrangThai);
            Assert.Equal(0, c.SoLanGiaHan);
            Assert.Null(c.NgayTra);
        });
        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma[0])).TrangThai);
        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma[1])).TrangThai);

        var nhatKy = await Db(scope).NhatKys.AsNoTracking().SingleAsync(x => x.HanhDong == "LapPhieuMuon");
        Assert.Equal(phieu.MaPhieuMuon.ToString(), nhatKy.MaDoiTuong);
        Assert.Equal(ThuThuId, nhatKy.MaNguoiDung);
        using var json = JsonDocument.Parse(nhatKy.ChiTiet!);
        Assert.Equal(doc.SoThe, json.RootElement.GetProperty("soThe").GetString());
    }

    [Fact]
    public async Task HanTraTheoSoNgayMuonTrongCauHinh_KhongVietCung()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await using (var scope = Host.NewScope())
        {
            DangNhapAdmin();
            var cauHinh = Service<Library.Application.Features.Admin.ICauHinhService>(scope);
            var q = await cauHinh.LayQuyDinhAsync();
            await cauHinh.CapNhatQuyDinhAsync(q with { SoNgayMuon = 30 });
        }
        DangNhapThuThu();

        var phieu = await MuonAsync(doc, ma[0]);

        Assert.Equal(Today.AddDays(30), phieu.ChiTiets.Single().HanTra);
    }

    [Fact]
    public async Task BanSaoDangMuon_Loi_VaKhongGhiGiChoCaPhieu()
    {
        var a = await TaoBanDocAsync();
        var b = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        await MuonAsync(a, ma[0]);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(b, ma[1], ma[0]));

        Assert.Contains(ex.Errors, e => e.Contains(ma[0]) && e.Contains("đang được mượn"));
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[1])).TrangThai); // cuốn hợp lệ cũng không bị mượn
        await using var scope = Host.NewScope();
        Assert.Equal(1, await Db(scope).PhieuMuons.CountAsync());
    }

    [Theory]
    [InlineData(TrangThaiBanSao.HuHong)]
    [InlineData(TrangThaiBanSao.Mat)]
    [InlineData(TrangThaiBanSao.ThanhLy)]
    public async Task BanSaoKhongSanSang_Loi(TrangThaiBanSao trangThai)
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await using (var scope = Host.NewScope())
        {
            var db = Db(scope);
            (await db.BanSaos.SingleAsync(x => x.MaCaBiet == ma[0])).TrangThai = trangThai;
            await db.SaveChangesAsync();
        }

        await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(doc, ma[0]));
    }

    [Fact]
    public async Task MaCaBietKhongTonTai_Loi()
    {
        var doc = await TaoBanDocAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(doc, "KHONGCO"));

        Assert.Contains(ex.Errors, e => e.Contains("KHONGCO"));
    }

    [Fact]
    public async Task MaTrungTrongPhieu_Loi()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(doc, ma[0], ma[0]));
    }

    [Fact]
    public async Task BanSaoDangGiuChoNguoiKhac_Loi()
    {
        var chuGiu = await TaoBanDocAsync();
        var khac = await TaoBanDocAsync();
        var (maDauSach, ma) = await TaoSachAsync();
        await GhiDatTruocAsync(chuGiu, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[0]);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(khac, ma[0]));

        Assert.Contains(ex.Errors, e => e.Contains("giữ cho bạn đọc khác"));
        Assert.Equal(TrangThaiBanSao.DangGiu, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task BanSaoDangGiuChoChinhHo_ThanhCong_DatTruocHoanTat()
    {
        var doc = await TaoBanDocAsync();
        var (maDauSach, ma) = await TaoSachAsync();
        var maDat = await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[0]);

        var phieu = await MuonAsync(doc, ma[0]);

        Assert.Equal(TrangThaiBanSao.DangMuon, (await DocBanSaoAsync(ma[0])).TrangThai);
        Assert.Single(phieu.ChiTiets);
        await using var scope = Host.NewScope();
        Assert.Equal(TrangThaiDatTruoc.HoanTat, (await Db(scope).DatTruocs.AsNoTracking().SingleAsync(d => d.MaDatTruoc == maDat)).TrangThai);
    }

    [Fact]
    public async Task BanSaoGiuTheoYeuCauMuonChoChinhHo_ThanhCong_YeuCauDaNhan()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        int maYeuCau;
        await using (var scope = Host.NewScope())
        {
            var db = Db(scope);
            var banSao = await db.BanSaos.SingleAsync(x => x.MaCaBiet == ma[0]);
            banSao.TrangThai = TrangThaiBanSao.DangGiu;
            var yc = new YeuCauMuon
            {
                MaBanDoc = doc.MaBanDoc, MaBanSao = banSao.MaBanSao, NgayYeuCau = Host.Clock.UtcNow,
                HanNhan = Host.Clock.UtcNow.AddDays(2), TrangThai = TrangThaiYeuCauMuon.ChoNhan,
            };
            db.YeuCauMuons.Add(yc);
            await db.SaveChangesAsync();
            maYeuCau = yc.MaYeuCau;
        }

        var phieu = await MuonAsync(doc, ma[0]);

        await using var scope2 = Host.NewScope();
        var daNhan = await Db(scope2).YeuCauMuons.AsNoTracking().SingleAsync(y => y.MaYeuCau == maYeuCau);
        Assert.Equal(TrangThaiYeuCauMuon.DaNhan, daNhan.TrangThai);
        Assert.Equal(phieu.MaPhieuMuon, daNhan.MaPhieuMuon);
    }

    [Fact]
    public async Task VuotSoCuonToiDa_Loi_KeCaCuonDangMuon()
    {
        var doc = await TaoBanDocAsync();
        var (_, dangMuon) = await TaoSachAsync(3);
        foreach (var m in dangMuon) await GhiDangMuonAsync(doc, m, Today.AddDays(7));
        var (_, moi) = await TaoSachAsync(3);

        // đang mượn 3, mượn thêm 3 → 6 > 5
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(doc, moi[0], moi[1], moi[2]));
        Assert.Contains("tối đa 2 cuốn", ex.Message);
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(moi[0])).TrangThai);

        // mượn thêm 2 → đúng 5, được
        var phieu = await MuonAsync(doc, moi[0], moi[1]);
        Assert.Equal(2, phieu.ChiTiets.Count);
    }

    [Fact]
    public async Task BanDocKhongDuDieuKien_Loi_KemLyDo()
    {
        var doc = await TaoBanDocAsync(trangThai: TrangThaiThe.BiKhoa, lyDoKhoa: "Vi phạm");
        var (_, ma) = await TaoSachAsync();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(doc, ma[0]));

        Assert.Contains(ex.Errors, e => e.Contains("khóa"));
        Assert.Equal(TrangThaiBanSao.SanSang, (await DocBanSaoAsync(ma[0])).TrangThai);
    }

    [Fact]
    public async Task SoTheKhongTonTai_404_VaCanDangNhap()
    {
        var (_, ma) = await TaoSachAsync();
        await using var scope = Host.NewScope();
        var loan = Service<ILoanService>(scope);

        await Assert.ThrowsAsync<NotFoundException>(() => loan.CreateLoanAsync(new TaoPhieuMuonRequest("TV0000000000", [ma[0]], null)));
    }

    [Fact]
    public async Task HaiBanDocCungMuonMotBanSao_NguoiSauBiTuChoi_BanSaoChiCoMotChiTietMo()
    {
        var a = await TaoBanDocAsync();
        var b = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await MuonAsync(a, ma[0]);

        await Assert.ThrowsAsync<BusinessRuleException>(() => MuonAsync(b, ma[0]));

        await using var scope = Host.NewScope();
        Assert.Equal(1, await Db(scope).ChiTietPhieuMuons.CountAsync(c => c.TrangThai == TrangThaiChiTietMuon.DangMuon));
    }
}

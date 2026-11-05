using Library.Application.Features.Loans;
using Library.Domain.Enums;
using Library.Domain.Exceptions;

namespace Library.UnitTests.Loans;

public class LoanEligibilityTests : LoanTestBase
{
    private async Task<Application.Features.Loans.Dtos.EligibilityDto> KiemTraAsync(Doc doc)
    {
        await using var scope = Host.NewScope();
        return await Service<ILoanService>(scope).CheckEligibilityAsync(doc.SoThe);
    }

    [Fact]
    public async Task HopLe_DuDieuKien()
    {
        var doc = await TaoBanDocAsync("Hợp lệ");

        var r = await KiemTraAsync(doc);

        Assert.True(r.Eligible);
        Assert.Empty(r.Reasons);
        Assert.Equal(0, r.SoCuonDangMuon);
        Assert.Equal(5, r.SoCuonConDuocMuon);
        Assert.Equal("Hợp lệ", r.BanDoc.HoTen);
        Assert.Equal(doc.SoThe, r.The.SoThe);
        Assert.Empty(r.BanSaoDangGiu);
    }

    [Fact]
    public async Task TheHetHan_KhongDuDieuKien()
    {
        var doc = await TaoBanDocAsync(hetHanSauNgay: -1);

        var r = await KiemTraAsync(doc);

        Assert.False(r.Eligible);
        Assert.Contains(r.Reasons, s => s.Contains("hết hạn"));
    }

    [Fact]
    public async Task TheHetHanDungHomNay_VanDuocMuon()
    {
        var doc = await TaoBanDocAsync(hetHanSauNgay: 0); // NgayHetHan >= Today

        Assert.True((await KiemTraAsync(doc)).Eligible);
    }

    [Fact]
    public async Task TheBiKhoa_NeuLyDo()
    {
        var doc = await TaoBanDocAsync(trangThai: TrangThaiThe.BiKhoa, lyDoKhoa: "Làm mất thẻ");

        var r = await KiemTraAsync(doc);

        Assert.False(r.Eligible);
        Assert.Contains(r.Reasons, s => s.Contains("khóa") && s.Contains("Làm mất thẻ"));
    }

    [Fact]
    public async Task TheDaThayThe_KhongDuDieuKien()
    {
        var doc = await TaoBanDocAsync(trangThai: TrangThaiThe.DaThayThe);

        var r = await KiemTraAsync(doc);

        Assert.False(r.Eligible);
        Assert.Contains(r.Reasons, s => s.Contains("thay thế"));
    }

    [Theory]
    [InlineData(TrangThaiChiTietMuon.QuaHan)]    // đã đánh dấu quá hạn
    [InlineData(TrangThaiChiTietMuon.DangMuon)]  // chưa đánh dấu nhưng HanTra < Today
    public async Task CoSachQuaHan_KhongDuDieuKien(TrangThaiChiTietMuon trangThai)
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(-2), trangThai);

        var r = await KiemTraAsync(doc);

        Assert.False(r.Eligible);
        Assert.Contains(r.Reasons, s => s.Contains("quá hạn"));
        Assert.Equal(1, r.SoCuonDangMuon); // cuốn quá hạn vẫn tính vào số cuốn đang mượn
    }

    [Fact]
    public async Task SachDangMuonChuaQuaHan_VanDuDieuKien_VaTruVaoSoCuonConLai()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(2);
        await GhiDangMuonAsync(doc, ma[0], Today.AddDays(5));
        await GhiDangMuonAsync(doc, ma[1], Today); // hạn đúng hôm nay chưa quá hạn

        var r = await KiemTraAsync(doc);

        Assert.True(r.Eligible);
        Assert.Equal(2, r.SoCuonDangMuon);
        Assert.Equal(3, r.SoCuonConDuocMuon);
    }

    [Fact]
    public async Task NoPhiChuaThanhToan_KhongDuDieuKien_PhiDaThuHoacMienThiKhongTinh()
    {
        var doc = await TaoBanDocAsync();
        await GhiPhiAsync(doc, 30_000, TrangThaiPhi.DaThanhToan);
        await GhiPhiAsync(doc, 30_000, TrangThaiPhi.Mien);
        Assert.True((await KiemTraAsync(doc)).Eligible);

        await GhiPhiAsync(doc, 12_000);
        var r = await KiemTraAsync(doc);

        Assert.False(r.Eligible);
        Assert.Contains(r.Reasons, s => s.Contains("nợ phí") && s.Contains("12.000"));
    }

    [Fact]
    public async Task DuSoCuonToiDa_KhongDuDieuKien()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(5);
        foreach (var m in ma) await GhiDangMuonAsync(doc, m, Today.AddDays(7));

        var r = await KiemTraAsync(doc);

        Assert.False(r.Eligible);
        Assert.Equal(5, r.SoCuonDangMuon);
        Assert.Equal(0, r.SoCuonConDuocMuon);
        Assert.Contains(r.Reasons, s => s.Contains("đủ 5 cuốn"));
    }

    [Fact]
    public async Task NhieuLyDoCungLuc_TraDayDu()
    {
        var doc = await TaoBanDocAsync(trangThai: TrangThaiThe.BiKhoa, hetHanSauNgay: -5, lyDoKhoa: "x");
        await GhiPhiAsync(doc, 5_000);

        var r = await KiemTraAsync(doc);

        Assert.Equal(3, r.Reasons.Count);
    }

    [Fact]
    public async Task BanSaoDangGiuChoBanDoc_DuocLietKe_KhongLietKeCuaNguoiKhac()
    {
        var doc = await TaoBanDocAsync();
        var khac = await TaoBanDocAsync();
        var (maDauSach, ma) = await TaoSachAsync(2);
        await GhiDatTruocAsync(doc, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[0]);
        await GhiDatTruocAsync(khac, maDauSach, TrangThaiDatTruoc.DangGiuSach, giuBanSao: ma[1]);

        var r = await KiemTraAsync(doc);

        var giu = Assert.Single(r.BanSaoDangGiu);
        Assert.Equal(ma[0], giu.MaCaBiet);
        Assert.NotNull(giu.HanGiu);
    }

    [Fact]
    public async Task SoTheKhongTonTai_404()
    {
        await using var scope = Host.NewScope();

        await Assert.ThrowsAsync<NotFoundException>(() => Service<ILoanService>(scope).CheckEligibilityAsync("TV9999999999"));
    }
}

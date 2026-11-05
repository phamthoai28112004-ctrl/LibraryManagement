using Library.Application.Features.Loans;
using Library.Application.Features.Loans.Dtos;
using Library.Domain.Enums;
using Library.Domain.Exceptions;

namespace Library.UnitTests.Loans;

public class LoanQueryTests : LoanTestBase
{
    private async Task<List<string>> TaoNhieuPhieuAsync(int soPhieu, int cuonMoiPhieu)
    {
        var maPhieus = new List<string>();
        for (var i = 0; i < soPhieu; i++)
        {
            var doc = await TaoBanDocAsync($"Bạn đọc {i}");
            var (_, ma) = await TaoSachAsync(cuonMoiPhieu);
            await using var scope = Host.NewScope();
            await Service<ILoanService>(scope).CreateLoanAsync(new TaoPhieuMuonRequest(doc.SoThe, ma, null));
            maPhieus.AddRange(ma);
        }
        return maPhieus;
    }

    [Fact]
    public async Task List_SoCauSqlCoDinh_KhongPhuThuocSoPhieuVaSoCuon()
    {
        async Task<int> DemAsync()
        {
            await using var scope = Host.NewScope();
            Host.Commands.Clear();
            var r = await Service<ILoanService>(scope).ListAsync(new LoanListQuery { PageSize = 50 });
            Assert.All(r.Items, p => Assert.NotEmpty(p.ChiTiets));
            return Host.Commands.Statements.Count;
        }

        await TaoNhieuPhieuAsync(2, 1);
        var it = await DemAsync();
        await TaoNhieuPhieuAsync(6, 3);
        var nhieu = await DemAsync();

        Assert.True(it <= 3, $"List phải có vài câu SQL (đếm + trang), thực tế {it}.");
        Assert.Equal(it, nhieu);
    }

    [Fact]
    public async Task Get_SoCauSqlCoDinh_VaDayDuThongTin()
    {
        var doc = await TaoBanDocAsync("Bạn đọc chi tiết");
        var (_, ma) = await TaoSachAsync(3, ten: "Sách chi tiết");
        PhieuMuonDto phieu;
        await using (var scope = Host.NewScope())
            phieu = await Service<ILoanService>(scope).CreateLoanAsync(new TaoPhieuMuonRequest(doc.SoThe, ma, null));

        await using var scope2 = Host.NewScope();
        Host.Commands.Clear();
        var dto = await Service<ILoanService>(scope2).GetAsync(phieu.MaPhieuMuon);

        Assert.True(Host.Commands.Statements.Count <= 2);
        Assert.Equal("Bạn đọc chi tiết", dto.HoTenBanDoc);
        Assert.Equal("Thủ thư", dto.TenThuThu);
        Assert.Equal(3, dto.ChiTiets.Count);
        Assert.All(dto.ChiTiets, c => Assert.Equal("Sách chi tiết", c.TenSach));
        Assert.Equal(ma, dto.ChiTiets.Select(c => c.MaCaBiet).Order());
        await Assert.ThrowsAsync<NotFoundException>(() => Service<ILoanService>(scope2).GetAsync(99999));
    }

    [Fact]
    public async Task List_LocTheoBanDocTrangThaiQuaHanVaNgay_MoiNhatTruoc()
    {
        var a = await TaoBanDocAsync("A");
        var b = await TaoBanDocAsync("B");
        var (_, maA) = await TaoSachAsync(2);
        var (_, maB) = await TaoSachAsync();

        // Phiếu của A: 1 cuốn đang mượn đúng hạn. Phiếu của B: 1 cuốn quá hạn.
        await GhiDangMuonAsync(a, maA[0], Today.AddDays(5));
        await GhiDangMuonAsync(b, maB[0], Today.AddDays(-3), TrangThaiChiTietMuon.QuaHan);
        // Phiếu của A đã trả hết.
        await GhiDangMuonAsync(a, maA[1], Today.AddDays(-30), TrangThaiChiTietMuon.DaTra);
        await using (var scope = Host.NewScope())
        {
            var db = Db(scope);
            var daTra = db.PhieuMuons.OrderByDescending(p => p.MaPhieuMuon).First();
            daTra.TrangThai = TrangThaiPhieuMuon.DaTraHet;
            daTra.NgayMuon = Host.Clock.UtcNow.AddDays(-40);
            await db.SaveChangesAsync();
        }

        await using var s = Host.NewScope();
        var loan = Service<ILoanService>(s);

        var tatCa = await loan.ListAsync(new LoanListQuery());
        Assert.Equal(3, tatCa.TotalItems);
        Assert.Equal(tatCa.Items.Select(p => p.NgayMuon).OrderByDescending(x => x), tatCa.Items.Select(p => p.NgayMuon));

        Assert.Equal(2, (await loan.ListAsync(new LoanListQuery { MaBanDoc = a.MaBanDoc })).TotalItems);
        Assert.Equal(1, (await loan.ListAsync(new LoanListQuery { TrangThai = TrangThaiPhieuMuon.DaTraHet })).TotalItems);

        var quaHan = await loan.ListAsync(new LoanListQuery { QuaHan = true });
        Assert.Equal(b.MaBanDoc, Assert.Single(quaHan.Items).MaBanDoc);
        Assert.Equal(2, (await loan.ListAsync(new LoanListQuery { QuaHan = false })).TotalItems);

        var homNay = Today;
        var gan = await loan.ListAsync(new LoanListQuery { From = homNay.AddDays(-25), To = homNay });
        Assert.Equal(2, gan.TotalItems); // bỏ phiếu 40 ngày trước
        var cu = await loan.ListAsync(new LoanListQuery { To = homNay.AddDays(-30) });
        Assert.Equal(1, cu.TotalItems);
    }

    [Fact]
    public async Task List_PhanTrang()
    {
        await TaoNhieuPhieuAsync(5, 1);
        await using var scope = Host.NewScope();

        var trang2 = await Service<ILoanService>(scope).ListAsync(new LoanListQuery { Page = 2, PageSize = 2 });

        Assert.Equal(5, trang2.TotalItems);
        Assert.Equal(2, trang2.Items.Count);
        Assert.Equal(2, trang2.Page);
    }
}

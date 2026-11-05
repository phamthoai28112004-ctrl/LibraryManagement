using Library.Application.Abstractions;
using Library.Application.Features.Loans;
using Library.Domain.Enums;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Loans;

public class LoanSeedTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<AsyncServiceScope> SeededAsync()
    {
        await _host.SeedAsync();
        return _host.NewScope();
    }

    [Fact]
    public async Task Seed_80PhieuMuonTrong90NgayGanNhat_DuCacTrangThai()
    {
        await using var scope = await SeededAsync();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var homNay = scope.ServiceProvider.GetRequiredService<IClock>().Today;

        var phieus = await db.PhieuMuons.AsNoTracking().Select(p => new { p.NgayMuon, p.TrangThai }).ToListAsync();
        Assert.Equal(80, phieus.Count);
        var som = DateTime.UtcNow.AddDays(-92);
        Assert.All(phieus, p => Assert.True(p.NgayMuon >= som && p.NgayMuon <= DateTime.UtcNow));

        var chiTiets = await db.ChiTietPhieuMuons.AsNoTracking().ToListAsync();
        Assert.Contains(chiTiets, c => c.TrangThai == TrangThaiChiTietMuon.DaTra && c.NgayTra!.Value > DateTime.MinValue);
        Assert.Contains(chiTiets, c => c.TrangThai == TrangThaiChiTietMuon.DangMuon && c.HanTra >= homNay);
        Assert.Contains(chiTiets, c => c.TrangThai == TrangThaiChiTietMuon.QuaHan && c.HanTra < homNay);
        Assert.Contains(chiTiets, c => c.SoLanGiaHan == 1);

        var phi = await db.KhoanPhis.AsNoTracking().ToListAsync();
        Assert.Contains(phi, f => f.TrangThai == TrangThaiPhi.DaThanhToan && f.NgayThanhToan != null);
        Assert.Contains(phi, f => f.TrangThai == TrangThaiPhi.ChuaThanhToan);
        Assert.Contains(phi, f => f.TrangThai == TrangThaiPhi.Mien);
        Assert.All(phi, f => Assert.True(f.SoTien > 0));
    }

    [Fact]
    public async Task Seed_NhatQuan_BanSaoDangMuonKhopChiTietDangMo_KhongMuonChong()
    {
        await using var scope = await SeededAsync();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var moMa = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan)
            .Select(c => c.MaBanSao).ToListAsync();
        var banSaoDangMuon = await db.BanSaos.AsNoTracking().Where(b => b.TrangThai == TrangThaiBanSao.DangMuon)
            .Select(b => b.MaBanSao).ToListAsync();

        Assert.Equal(moMa.Count, moMa.Distinct().Count()); // mỗi bản sao tối đa một lượt mở
        Assert.Equal(moMa.Order(), banSaoDangMuon.Order());

        // Không có hai lượt mượn chồng thời gian trên cùng bản sao.
        var luot = await db.ChiTietPhieuMuons.AsNoTracking()
            .Select(c => new { c.MaBanSao, Tu = c.PhieuMuon.NgayMuon, Den = c.NgayTra ?? DateTime.MaxValue }).ToListAsync();
        foreach (var nhom in luot.GroupBy(x => x.MaBanSao))
        {
            var xep = nhom.OrderBy(x => x.Tu).ToList();
            for (var i = 1; i < xep.Count; i++)
                Assert.True(xep[i].Tu >= xep[i - 1].Den, $"Bản sao {nhom.Key} bị mượn chồng thời gian.");
        }

        // Không bạn đọc nào vượt số cuốn tối đa đồng thời.
        var theoBanDoc = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan)
            .GroupBy(c => c.PhieuMuon.TheThuVien.MaBanDoc).Select(g => g.Count()).ToListAsync();
        Assert.All(theoBanDoc, n => Assert.True(n <= 5));

        // PhieuMuon DaTraHet ⇔ không còn chi tiết mở.
        var phieus = await db.PhieuMuons.AsNoTracking()
            .Select(p => new { p.TrangThai, ConMo = p.ChiTiets.Any(c => c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan) })
            .ToListAsync();
        Assert.All(phieus, p => Assert.Equal(p.ConMo, p.TrangThai == TrangThaiPhieuMuon.DangMuon));
    }

    [Fact]
    public async Task Seed_NgayMuonKhongTruocNgayCapThe()
    {
        await using var scope = await SeededAsync();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var rows = await db.PhieuMuons.AsNoTracking().Select(p => new { p.NgayMuon, p.TheThuVien.NgayCap }).ToListAsync();

        Assert.All(rows, r => Assert.True(
            DateOnly.FromDateTime(r.NgayMuon.AddHours(7)) >= r.NgayCap, "Phiếu mượn trước ngày cấp thẻ."));
    }

    [Fact]
    public async Task Seed_Bandoc4CoDungMotCuonQuaHan_BiChanMuon()
    {
        await using var scope = await SeededAsync();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var loan = scope.ServiceProvider.GetRequiredService<ILoanService>();
        var homNay = scope.ServiceProvider.GetRequiredService<IClock>().Today;

        var soThe = await db.TheThuViens.Where(t => t.BanDoc.NguoiDung!.UserName == "bandoc4").Select(t => t.SoThe).SingleAsync();
        var quaHan = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.TheThuVien.SoThe == soThe && c.TrangThai != TrangThaiChiTietMuon.DaTra).ToListAsync();

        var cuon = Assert.Single(quaHan);
        Assert.True(cuon.HanTra < homNay);
        var r = await loan.CheckEligibilityAsync(soThe);
        Assert.False(r.Eligible);
        Assert.Contains(r.Reasons, s => s.Contains("quá hạn"));
    }

    [Fact]
    public async Task Seed_Bandoc1Den3DuDieuKienMuon_5VaTreo6KhongDu()
    {
        await using var scope = await SeededAsync();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var loan = scope.ServiceProvider.GetRequiredService<ILoanService>();

        async Task<Application.Features.Loans.Dtos.EligibilityDto> Kt(string ten)
        {
            var soThe = await db.TheThuViens.Where(t => t.BanDoc.NguoiDung!.UserName == ten && t.TrangThai != TrangThaiThe.DaThayThe)
                .Select(t => t.SoThe).SingleAsync();
            return await loan.CheckEligibilityAsync(soThe);
        }

        foreach (var ten in new[] { "bandoc1", "bandoc2", "bandoc3" })
            Assert.True((await Kt(ten)).Eligible, $"{ten} phải đủ điều kiện mượn.");
        Assert.False((await Kt("bandoc5")).Eligible); // thẻ hết hạn
        Assert.False((await Kt("bandoc6")).Eligible); // thẻ bị khóa
    }

    [Fact]
    public async Task Seed_CoDauSachMotBanDangDuocMuon_DeDemoDatTruoc()
    {
        await using var scope = await SeededAsync();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var soDau = await db.DauSachs.AsNoTracking()
            .CountAsync(d => d.BanSaos.Count == 1 && d.BanSaos.All(b => b.TrangThai == TrangThaiBanSao.DangMuon));

        Assert.True(soDau >= 3, $"Cần vài đầu sách chỉ 1 bản và đang được mượn, thực tế {soDau}.");
    }

    [Fact]
    public async Task Seed_ChayLaiKhongNhanDoi()
    {
        await _host.SeedAsync();
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Equal(80, await db.PhieuMuons.CountAsync());
    }
}

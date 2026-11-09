using Library.Application.Abstractions;
using Library.Application.Features.Loans;
using Library.Domain.Enums;
using Library.Infrastructure.BackgroundJobs;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Reservations;

public class ReservationSeedTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<AsyncServiceScope> SeededAsync()
    {
        await _host.SeedAsync();
        return _host.NewScope();
    }

    private static AppDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<AppDbContext>();

    [Fact]
    public async Task Seed_DuTrangThaiDatTruoc_YeuCau_VaPhi()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);

        var datTruoc = await db.DatTruocs.AsNoTracking().Select(d => d.TrangThai).Distinct().ToListAsync();
        Assert.Equal(Enum.GetValues<TrangThaiDatTruoc>().Order(), datTruoc.Order());

        var yeuCau = await db.YeuCauMuons.AsNoTracking().Select(y => y.TrangThai).Distinct().ToListAsync();
        Assert.Equal(Enum.GetValues<TrangThaiYeuCauMuon>().Order(), yeuCau.Order());

        var trangThaiPhi = await db.KhoanPhis.AsNoTracking().Select(f => f.TrangThai).Distinct().ToListAsync();
        Assert.Equal(Enum.GetValues<TrangThaiPhi>().Order(), trangThaiPhi.Order());

        var loaiPhi = await db.KhoanPhis.AsNoTracking().Select(f => f.LoaiPhi).Distinct().ToListAsync();
        Assert.Equal(Enum.GetValues<LoaiPhi>().Order(), loaiPhi.Order());
    }

    [Fact]
    public async Task Seed_BanSaoDangGiu_KhopDungMotLuotGiuHoatDong()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);

        var giuDatTruoc = await db.DatTruocs.AsNoTracking()
            .Where(d => d.TrangThai == TrangThaiDatTruoc.DangGiuSach).Select(d => d.MaBanSaoGiu!.Value).ToListAsync();
        var giuYeuCau = await db.YeuCauMuons.AsNoTracking()
            .Where(y => y.TrangThai == TrangThaiYeuCauMuon.ChoNhan).Select(y => y.MaBanSao).ToListAsync();
        var luotGiu = giuDatTruoc.Concat(giuYeuCau).ToList();
        var banSaoDangGiu = await db.BanSaos.AsNoTracking()
            .Where(b => b.TrangThai == TrangThaiBanSao.DangGiu).Select(b => b.MaBanSao).ToListAsync();

        Assert.NotEmpty(banSaoDangGiu);
        Assert.Equal(luotGiu.Count, luotGiu.Distinct().Count());
        Assert.Equal(banSaoDangGiu.Order(), luotGiu.Order());
    }

    [Fact]
    public async Task Seed_DangCho_ChiODauSachHetBanSanSang_VaHangChoCoNhieuNguoi()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);

        var dauSachCho = await db.DatTruocs.AsNoTracking()
            .Where(d => d.TrangThai == TrangThaiDatTruoc.DangCho).Select(d => d.MaDauSach).ToListAsync();

        Assert.False(await db.BanSaos.AnyAsync(b => dauSachCho.Contains(b.MaDauSach) && b.TrangThai == TrangThaiBanSao.SanSang));
        Assert.True(dauSachCho.GroupBy(x => x).Any(g => g.Count() >= 2), "Cần ít nhất một hàng chờ nhiều người để demo vị trí.");
    }

    [Fact]
    public async Task Seed_DatTruocVaYeuCau_ChiCuaBanDocCoTaiKhoan_KhongVuotQD09()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);

        Assert.False(await db.DatTruocs.AnyAsync(d => d.BanDoc.MaNguoiDung == null));
        Assert.False(await db.YeuCauMuons.AnyAsync(y => y.BanDoc.MaNguoiDung == null));

        var hoatDong = await db.DatTruocs.AsNoTracking()
            .Where(d => d.TrangThai == TrangThaiDatTruoc.DangCho || d.TrangThai == TrangThaiDatTruoc.DangGiuSach)
            .GroupBy(d => d.MaBanDoc).Select(g => g.Count()).ToListAsync();
        Assert.All(hoatDong, n => Assert.True(n <= 3));
    }

    [Fact]
    public async Task Seed_YeuCauDaNhan_GanVoiPhieuTrucTuyenCungBanDocVaBanSao()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);

        var rows = await db.YeuCauMuons.AsNoTracking()
            .Where(y => y.TrangThai == TrangThaiYeuCauMuon.DaNhan)
            .Select(y => new
            {
                y.MaBanDoc, y.MaBanSao,
                Nguon = y.PhieuMuon!.Nguon,
                MaBanDocPhieu = y.PhieuMuon.TheThuVien.MaBanDoc,
                BanSaoPhieu = y.PhieuMuon.ChiTiets.Select(c => c.MaBanSao).ToList(),
            }).ToListAsync();

        Assert.NotEmpty(rows);
        Assert.All(rows, r =>
        {
            Assert.Equal(NguonPhieuMuon.TrucTuyen, r.Nguon);
            Assert.Equal(r.MaBanDoc, r.MaBanDocPhieu);
            Assert.Contains(r.MaBanSao, r.BanSaoPhieu);
        });
    }

    [Fact]
    public async Task Seed_BanSaoMatHoacHuHong_KhopLuotMuonCuoi()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);

        var mat = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.TrangThai == TrangThaiChiTietMuon.Mat).Select(c => c.BanSao.TrangThai).ToListAsync();
        var huHong = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.TinhTrangKhiTra == TinhTrangKhiTra.HuHong).Select(c => c.BanSao.TrangThai).ToListAsync();

        Assert.NotEmpty(mat);
        Assert.NotEmpty(huHong);
        Assert.All(mat, t => Assert.Equal(TrangThaiBanSao.Mat, t));
        Assert.All(huHong, t => Assert.Equal(TrangThaiBanSao.HuHong, t));
    }

    [Fact]
    public async Task Seed_ChoNhanVaGiuSach_ChuaHetHan_TacVuNenKhongHuyNgay()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);
        var soGiu = await db.DatTruocs.CountAsync(d => d.TrangThai == TrangThaiDatTruoc.DangGiuSach);
        var soCho = await db.YeuCauMuons.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.ChoNhan);

        await scope.ServiceProvider.GetRequiredService<DailyJobService>().RunOnceAsync();

        await using var kiemTra = _host.NewScope();
        var sau = Db(kiemTra);
        Assert.Equal(soGiu, await sau.DatTruocs.CountAsync(d => d.TrangThai == TrangThaiDatTruoc.DangGiuSach));
        Assert.Equal(soCho, await sau.YeuCauMuons.CountAsync(y => y.TrangThai == TrangThaiYeuCauMuon.ChoNhan));
    }

    [Fact]
    public async Task Seed_Bandoc1Den3VanDuDieuKien_Bandoc4BiChanVi1CuonQuaHan()
    {
        await using var scope = await SeededAsync();
        var db = Db(scope);
        var loan = scope.ServiceProvider.GetRequiredService<ILoanService>();
        var homNay = scope.ServiceProvider.GetRequiredService<IClock>().Today;

        foreach (var ten in new[] { "bandoc1", "bandoc2", "bandoc3" })
        {
            var soThe = await db.TheThuViens.Where(t => t.BanDoc.NguoiDung!.UserName == ten).Select(t => t.SoThe).SingleAsync();
            Assert.True((await loan.CheckEligibilityAsync(soThe)).Eligible, $"{ten} phải đủ điều kiện mượn.");
        }

        var quaHan = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.TheThuVien.BanDoc.NguoiDung!.UserName == "bandoc4" && c.TrangThai == TrangThaiChiTietMuon.QuaHan)
            .ToListAsync();
        Assert.True(Assert.Single(quaHan).HanTra < homNay);
    }

    [Fact]
    public async Task Seed_ChayLaiKhongNhanDoi()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var soDat = await Db(scope).DatTruocs.CountAsync();
        var soYeuCau = await Db(scope).YeuCauMuons.CountAsync();
        var soThongBao = await Db(scope).ThongBaos.CountAsync();

        await _host.SeedAsync();

        Assert.Equal(soDat, await Db(scope).DatTruocs.CountAsync());
        Assert.Equal(soYeuCau, await Db(scope).YeuCauMuons.CountAsync());
        Assert.Equal(soThongBao, await Db(scope).ThongBaos.CountAsync());
    }
}

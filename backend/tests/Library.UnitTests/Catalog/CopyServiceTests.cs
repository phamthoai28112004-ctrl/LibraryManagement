using Library.Application.Features.Books;
using Library.Application.Features.Books.Dtos;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Catalog;

public class CopyServiceTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private async Task<(ICopyService Service, AppDbContext Db, int MaDauSach, int MaDauSach2)> ChuanBiAsync(AsyncServiceScope scope)
    {
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var nen = await CatalogData.TaoNenAsync(db);
        var s1 = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Sách 1", soBanSanSang: 0);
        var s2 = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Sách 2", soBanSanSang: 0);
        return (scope.ServiceProvider.GetRequiredService<ICopyService>(), db, s1.MaDauSach, s2.MaDauSach);
    }

    [Fact]
    public async Task Create_SinhMaCaBietLienTiepTheoDinhDangCBVaSauChuSo_DungChungChoMoiDauSach()
    {
        await using var scope = _host.NewScope();
        var (service, _, s1, s2) = await ChuanBiAsync(scope);

        var lo1 = await service.CreateAsync(s1, new TaoBanSaoRequest(3, "A1-01", null));
        var lo2 = await service.CreateAsync(s2, new TaoBanSaoRequest(2, null, null));
        var lo3 = await service.CreateAsync(s1, new TaoBanSaoRequest(1, null, null));

        Assert.Equal(["CB000001", "CB000002", "CB000003"], lo1.Select(x => x.MaCaBiet));
        Assert.Equal(["CB000004", "CB000005"], lo2.Select(x => x.MaCaBiet));
        Assert.Equal("CB000006", Assert.Single(lo3).MaCaBiet);
        Assert.All(lo1, x =>
        {
            Assert.Equal(TrangThaiBanSao.SanSang, x.TrangThai);
            Assert.Equal("A1-01", x.ViTriKe);
            Assert.Equal("Sách 1", x.TenSach);
        });
    }

    [Fact]
    public async Task Create_TiepNoiSauMaLonNhatDaCo_BoQuaMaKhongThuocDinhDangCB()
    {
        await using var scope = _host.NewScope();
        var (service, db, s1, _) = await ChuanBiAsync(scope); // các bản sao test dùng tiền tố "TS"
        var khac = await CatalogData.TaoSachAsync(db, (await db.TheLoais.FirstAsync()).MaTheLoai, "Có mã CB", 0);
        var cu = CatalogData.MoiBanSao(db, TrangThaiBanSao.SanSang);
        cu.MaCaBiet = "CB000041";
        khac.BanSaos.Add(cu);
        await db.SaveChangesAsync();

        var moi = await service.CreateAsync(s1, new TaoBanSaoRequest(1, null, null));

        Assert.Equal("CB000042", moi[0].MaCaBiet);
    }

    [Fact]
    public async Task Create_NgayNhapMacDinhLaHomNay_VaLuuVaoCSDL()
    {
        await using var scope = _host.NewScope();
        var (service, db, s1, _) = await ChuanBiAsync(scope);
        var homNay = scope.ServiceProvider.GetRequiredService<Library.Application.Abstractions.IClock>().Today;

        var created = await service.CreateAsync(s1, new TaoBanSaoRequest(1, "  ", null));
        var withDate = await service.CreateAsync(s1, new TaoBanSaoRequest(1, null, new DateOnly(2024, 5, 1)));

        Assert.Equal(homNay, created[0].NgayNhap);
        Assert.Null(created[0].ViTriKe);
        Assert.Equal(new DateOnly(2024, 5, 1), withDate[0].NgayNhap);
        Assert.Equal(2, await db.BanSaos.CountAsync(x => x.MaDauSach == s1));
    }

    [Fact]
    public async Task Create_DauSachKhongTonTaiHoacDaXoaMem_Tra404()
    {
        await using var scope = _host.NewScope();
        var (service, db, s1, _) = await ChuanBiAsync(scope);
        (await db.DauSachs.FindAsync(s1))!.DaXoa = true;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(s1, new TaoBanSaoRequest(1, null, null)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(999, new TaoBanSaoRequest(1, null, null)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.ListByBookAsync(s1));
    }

    [Fact]
    public async Task ListByBook_TraMoiTrangThai_SapTheoMaCaBiet()
    {
        await using var scope = _host.NewScope();
        var (service, _, s1, s2) = await ChuanBiAsync(scope);
        await service.CreateAsync(s1, new TaoBanSaoRequest(2, null, null));
        await service.CreateAsync(s2, new TaoBanSaoRequest(1, null, null));

        var ds = await service.ListByBookAsync(s1);

        Assert.Equal(["CB000001", "CB000002"], ds.Select(x => x.MaCaBiet));
    }

    [Fact]
    public async Task GetByCode_KhongPhanBietHoaThuongVaKhoangTrang_Tra404KhiSai()
    {
        await using var scope = _host.NewScope();
        var (service, _, s1, _) = await ChuanBiAsync(scope);
        await service.CreateAsync(s1, new TaoBanSaoRequest(1, null, null));

        var dto = await service.GetByCodeAsync(" cb000001 ");

        Assert.Equal("CB000001", dto.MaCaBiet);
        Assert.Equal("Sách 1", dto.TenSach);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByCodeAsync("CB999999"));
    }

    // ---------- Sửa ----------

    [Theory]
    [InlineData(TrangThaiBanSao.HuHong)]
    [InlineData(TrangThaiBanSao.ThanhLy)]
    [InlineData(TrangThaiBanSao.Mat)]
    public async Task Update_SanSangDoiSangHuHongThanhLyMat_ThanhCong_VaCoTheDoiLaiSanSang(TrangThaiBanSao dich)
    {
        await using var scope = _host.NewScope();
        var (service, _, s1, _) = await ChuanBiAsync(scope);
        var copy = (await service.CreateAsync(s1, new TaoBanSaoRequest(1, "A1", null)))[0];

        var doi = await service.UpdateAsync(copy.MaBanSao, new CapNhatBanSaoRequest("B2", "ghi chú", dich));
        var lai = await service.UpdateAsync(copy.MaBanSao, new CapNhatBanSaoRequest("B2", null, TrangThaiBanSao.SanSang));

        Assert.Equal(dich, doi.TrangThai);
        Assert.Equal(("B2", "ghi chú"), (doi.ViTriKe, doi.GhiChu));
        Assert.Equal(TrangThaiBanSao.SanSang, lai.TrangThai);
        Assert.Null(lai.GhiChu);
    }

    [Theory]
    [InlineData(TrangThaiBanSao.DangMuon)]
    [InlineData(TrangThaiBanSao.DangGiu)]
    public async Task Update_BanSaoDangMuonHoacDangGiu_KhongDoiDuocTrangThai_NhungSuaDuocViTriVaGhiChu(TrangThaiBanSao hienTai)
    {
        await using var scope = _host.NewScope();
        var (service, db, s1, _) = await ChuanBiAsync(scope);
        var copy = (await service.CreateAsync(s1, new TaoBanSaoRequest(1, "A1", null)))[0];
        (await db.BanSaos.FindAsync(copy.MaBanSao))!.TrangThai = hienTai;
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(copy.MaBanSao, new CapNhatBanSaoRequest("A1", null, TrangThaiBanSao.HuHong)));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(copy.MaBanSao, new CapNhatBanSaoRequest("A1", null, TrangThaiBanSao.SanSang)));
        var ok = await service.UpdateAsync(copy.MaBanSao, new CapNhatBanSaoRequest("C3", "đổi kệ", hienTai));

        Assert.Equal(hienTai, ok.TrangThai);
        Assert.Equal("C3", ok.ViTriKe);
    }

    [Theory]
    [InlineData(TrangThaiBanSao.DangMuon)]
    [InlineData(TrangThaiBanSao.DangGiu)]
    public async Task Update_KhongChoDoiSangDangMuonHoacDangGiuBangTay(TrangThaiBanSao dich)
    {
        await using var scope = _host.NewScope();
        var (service, _, s1, _) = await ChuanBiAsync(scope);
        var copy = (await service.CreateAsync(s1, new TaoBanSaoRequest(1, null, null)))[0];

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(copy.MaBanSao, new CapNhatBanSaoRequest(null, null, dich)));
    }

    [Fact]
    public async Task Update_KhongTonTai_Tra404()
    {
        await using var scope = _host.NewScope();
        var (service, _, _, _) = await ChuanBiAsync(scope);

        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(999, new CapNhatBanSaoRequest(null, null, TrangThaiBanSao.SanSang)));
    }
}

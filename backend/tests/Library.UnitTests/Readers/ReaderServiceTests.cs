using Library.Application.Abstractions;
using Library.Application.Features.Admin;
using Library.Application.Features.Readers;
using Library.Application.Features.Readers.Dtos;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Library.UnitTests.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Readers;

public class ReaderServiceTests : IDisposable
{
    private readonly AuthTestHost _host = new();

    public void Dispose() => _host.Dispose();

    private static LuuBanDocRequest Req(string hoTen = "Nguyễn Văn An", string soGiayTo = "079001", LoaiBanDoc loai = LoaiBanDoc.SinhVien)
        => new(hoTen, new DateOnly(2003, 5, 1), GioiTinh.Nam, loai, soGiayTo, "an@example.com", "0912345678", "Quận 1");

    private static DateOnly Today(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<IClock>().Today;

    // ---------- Bạn đọc ----------

    [Fact]
    public async Task Create_LuuHoSo_ChuaCoTheVaChuaCoTaiKhoan()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();

        var dto = await service.CreateAsync(Req("  Nguyễn Văn An ", " 079001 ") with { Email = " ", DiaChi = null });

        Assert.Equal("Nguyễn Văn An", dto.HoTen);
        Assert.Equal("079001", dto.SoGiayTo);
        Assert.Null(dto.Email);
        Assert.False(dto.CoTaiKhoan);
        Assert.Null(dto.The); // SPEC: thẻ cấp riêng qua POST /readers/{id}/cards
        Assert.Empty(dto.DangMuon);
        Assert.Equal(0, dto.TongPhiChuaTra);
    }

    [Fact]
    public async Task Create_TrungSoGiayTo_Tra409_Update_TrungVoiNguoiKhac_Tra409_GiuNguyenCuaMinh_ThanhCong()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var a = await service.CreateAsync(Req("A", "111"));
        var b = await service.CreateAsync(Req("B", "222"));

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(Req("C", " 111 ")));
        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(b.MaBanDoc, Req("B", "111")));
        var ok = await service.UpdateAsync(a.MaBanDoc, Req("A sửa", "111"));

        Assert.Equal("A sửa", ok.HoTen);
        await Assert.ThrowsAsync<NotFoundException>(() => service.UpdateAsync(999, Req()));
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(999));
    }

    // ---------- Cấp thẻ ----------

    [Fact]
    public async Task IssueCard_TheDauTien_SinhSoTheTVNamVaSauChuSo_HanTheTheoQD01()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var homNay = Today(scope);
        var reader = await service.CreateAsync(Req());

        var the = await service.IssueCardAsync(reader.MaBanDoc);

        Assert.Equal($"TV{homNay.Year}000001", the.SoThe);
        Assert.Equal(homNay, the.NgayCap);
        Assert.Equal(homNay.AddMonths(12), the.NgayHetHan);
        Assert.Equal(TrangThaiThe.HoatDong, the.TrangThai);
        Assert.Equal(the.MaThe, (await service.GetAsync(reader.MaBanDoc)).The!.MaThe);
    }

    [Fact]
    public async Task IssueCard_HanTheDocTuQuyDinh_KhongVietCung()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        await scope.ServiceProvider.GetRequiredService<ICauHinhService>().DatGiaTriAsync(CauHinhKeys.SoThangHieuLucThe, "6");
        var reader = await service.CreateAsync(Req());

        var the = await service.IssueCardAsync(reader.MaBanDoc);

        Assert.Equal(Today(scope).AddMonths(6), the.NgayHetHan);
    }

    [Fact]
    public async Task IssueCard_BanDocDaCoThe_TheCuThanhDaThayThe_TheMoiCoSoTiepTheo()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reader = await service.CreateAsync(Req());
        var cu = await service.IssueCardAsync(reader.MaBanDoc);

        var moi = await service.IssueCardAsync(reader.MaBanDoc);

        Assert.NotEqual(cu.MaThe, moi.MaThe);
        Assert.EndsWith("000002", moi.SoThe);
        Assert.Equal(TrangThaiThe.DaThayThe, (await db.TheThuViens.AsNoTracking().FirstAsync(t => t.MaThe == cu.MaThe)).TrangThai);
        Assert.Equal(moi.MaThe, (await service.GetAsync(reader.MaBanDoc)).The!.MaThe);
        Assert.Equal(1, await db.TheThuViens.CountAsync(t => t.MaBanDoc == reader.MaBanDoc && t.TrangThai != TrangThaiThe.DaThayThe));
    }

    [Fact]
    public async Task IssueCard_ThayTheKeCaTheDangBiKhoa()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var reader = await service.CreateAsync(Req());
        var cu = await service.IssueCardAsync(reader.MaBanDoc);
        await service.LockCardAsync(cu.MaThe, new KhoaTheRequest("Mất thẻ"));

        var moi = await service.IssueCardAsync(reader.MaBanDoc);

        Assert.Equal(TrangThaiThe.HoatDong, moi.TrangThai);
        Assert.Null(moi.LyDoKhoa);
    }

    [Fact]
    public async Task IssueCard_SoTheTiepNoiSoLonNhatCuaNam_KhongBiAnhHuongBoiNamKhac()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var homNay = Today(scope);
        var khac = await service.CreateAsync(Req("Cũ", "900"));
        var reader = await service.CreateAsync(Req("Mới", "901"));
        db.TheThuViens.AddRange(
            new TheThuVien { MaBanDoc = khac.MaBanDoc, SoThe = $"TV{homNay.Year}000041", NgayCap = homNay.AddDays(-9), NgayHetHan = homNay.AddDays(300), TrangThai = TrangThaiThe.DaThayThe },
            new TheThuVien { MaBanDoc = khac.MaBanDoc, SoThe = $"TV{homNay.Year - 1}000999", NgayCap = homNay.AddDays(-400), NgayHetHan = homNay.AddDays(-35), TrangThai = TrangThaiThe.DaThayThe });
        await db.SaveChangesAsync();

        var the = await service.IssueCardAsync(reader.MaBanDoc);

        Assert.Equal($"TV{homNay.Year}000042", the.SoThe);
    }

    [Fact]
    public async Task IssueCard_BanDocKhongTonTai_Tra404_GhiNhatKy()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reader = await service.CreateAsync(Req());

        await Assert.ThrowsAsync<NotFoundException>(() => service.IssueCardAsync(999));
        var the = await service.IssueCardAsync(reader.MaBanDoc);

        Assert.True(await db.NhatKys.AnyAsync(x => x.HanhDong == "CapThe" && x.MaDoiTuong == the.SoThe));
    }

    // ---------- Gia hạn ----------

    private async Task<(IReaderService Service, AppDbContext Db, TheThuVienDto The)> TheMoiAsync(AsyncServiceScope scope)
    {
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reader = await service.CreateAsync(Req());
        return (service, db, await service.IssueCardAsync(reader.MaBanDoc));
    }

    private static async Task DatNgayHetHanAsync(AppDbContext db, int maThe, DateOnly ngayCap, DateOnly ngayHetHan)
    {
        var the = await db.TheThuViens.FirstAsync(t => t.MaThe == maThe);
        the.NgayCap = ngayCap;
        the.NgayHetHan = ngayHetHan;
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Renew_TheConHan_CongThemTuNgayHetHanHienTai()
    {
        await using var scope = _host.NewScope();
        var (service, db, the) = await TheMoiAsync(scope);
        var homNay = Today(scope);
        await DatNgayHetHanAsync(db, the.MaThe, homNay.AddMonths(-6), homNay.AddMonths(2));

        var moi = await service.RenewCardAsync(the.MaThe);

        Assert.Equal(homNay.AddMonths(2).AddMonths(12), moi.NgayHetHan);
        Assert.Equal(TrangThaiThe.HoatDong, moi.TrangThai);
    }

    [Fact]
    public async Task Renew_TheDaHetHan_TinhTuHomNay()
    {
        await using var scope = _host.NewScope();
        var (service, db, the) = await TheMoiAsync(scope);
        var homNay = Today(scope);
        await DatNgayHetHanAsync(db, the.MaThe, homNay.AddMonths(-14), homNay.AddDays(-45));

        var moi = await service.RenewCardAsync(the.MaThe);

        Assert.Equal(homNay.AddMonths(12), moi.NgayHetHan);
    }

    [Fact]
    public async Task Renew_TheBiKhoaHoacDaThayThe_Tra400_KhongTonTai_Tra404()
    {
        await using var scope = _host.NewScope();
        var (service, _, the) = await TheMoiAsync(scope);
        await service.LockCardAsync(the.MaThe, new KhoaTheRequest("Vi phạm"));

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.RenewCardAsync(the.MaThe));

        await service.UnlockCardAsync(the.MaThe);
        await service.IssueCardAsync(the.MaBanDoc); // thẻ cũ → DaThayThe
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.RenewCardAsync(the.MaThe));
        await Assert.ThrowsAsync<NotFoundException>(() => service.RenewCardAsync(999));
    }

    [Fact]
    public async Task Renew_GhiNhatKy()
    {
        await using var scope = _host.NewScope();
        var (service, db, the) = await TheMoiAsync(scope);

        await service.RenewCardAsync(the.MaThe);

        Assert.True(await db.NhatKys.AnyAsync(x => x.HanhDong == "GiaHanThe" && x.MaDoiTuong == the.SoThe));
    }

    // ---------- Khóa / mở khóa ----------

    [Fact]
    public async Task Lock_CanLyDo_GhiLyDoVaNhatKy()
    {
        await using var scope = _host.NewScope();
        var (service, db, the) = await TheMoiAsync(scope);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.LockCardAsync(the.MaThe, new KhoaTheRequest("   ")));
        var khoa = await service.LockCardAsync(the.MaThe, new KhoaTheRequest("  Mất thẻ  "));

        Assert.Equal(TrangThaiThe.BiKhoa, khoa.TrangThai);
        Assert.Equal("Mất thẻ", khoa.LyDoKhoa);
        var log = await db.NhatKys.SingleAsync(x => x.HanhDong == "KhoaThe");
        Assert.Equal(the.SoThe, log.MaDoiTuong);
        Assert.Equal("Mất thẻ", System.Text.Json.JsonDocument.Parse(log.ChiTiet!).RootElement.GetProperty("lyDo").GetString());
    }

    [Fact]
    public async Task Lock_TheDaKhoaHoacDaThayThe_Tra400()
    {
        await using var scope = _host.NewScope();
        var (service, _, the) = await TheMoiAsync(scope);
        await service.LockCardAsync(the.MaThe, new KhoaTheRequest("a"));

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.LockCardAsync(the.MaThe, new KhoaTheRequest("b")));

        await service.UnlockCardAsync(the.MaThe);
        await service.IssueCardAsync(the.MaBanDoc);
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.LockCardAsync(the.MaThe, new KhoaTheRequest("c")));
        await Assert.ThrowsAsync<NotFoundException>(() => service.LockCardAsync(999, new KhoaTheRequest("d")));
    }

    [Fact]
    public async Task Unlock_XoaLyDo_VaChiMoDuocTheDangBiKhoa()
    {
        await using var scope = _host.NewScope();
        var (service, db, the) = await TheMoiAsync(scope);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UnlockCardAsync(the.MaThe)); // đang hoạt động
        await service.LockCardAsync(the.MaThe, new KhoaTheRequest("Vi phạm"));
        var mo = await service.UnlockCardAsync(the.MaThe);

        Assert.Equal(TrangThaiThe.HoatDong, mo.TrangThai);
        Assert.Null(mo.LyDoKhoa);
        Assert.True(await db.NhatKys.AnyAsync(x => x.HanhDong == "MoKhoaThe"));
        await Assert.ThrowsAsync<NotFoundException>(() => service.UnlockCardAsync(999));
    }

    // ---------- Tra cứu ----------

    [Fact]
    public async Task List_TimTheoTenSoGiayToSoTheVaLocTheoLoai()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var an = await service.CreateAsync(Req("Nguyễn Văn An", "111"));
        await service.CreateAsync(Req("Trần Thị Bình", "222", LoaiBanDoc.GiangVien));
        await service.CreateAsync(Req("Lê Văn Cường", "333"));
        var the = await service.IssueCardAsync(an.MaBanDoc);

        static List<string> Ten(Library.Application.Common.PagedResult<ReaderListItemDto> r) => r.Items.Select(x => x.HoTen).ToList();

        Assert.Equal(["Nguyễn Văn An"], Ten(await service.ListAsync(new ReaderListQuery { Keyword = "Văn An" })));
        Assert.Equal(["Trần Thị Bình"], Ten(await service.ListAsync(new ReaderListQuery { Keyword = "222" })));
        Assert.Equal(["Nguyễn Văn An"], Ten(await service.ListAsync(new ReaderListQuery { Keyword = the.SoThe })));
        Assert.Equal(["Trần Thị Bình"], Ten(await service.ListAsync(new ReaderListQuery { LoaiBanDoc = LoaiBanDoc.GiangVien })));
        Assert.Equal(3, (await service.ListAsync(new ReaderListQuery())).TotalItems);
        Assert.Empty((await service.ListAsync(new ReaderListQuery { Keyword = "không có" })).Items);
    }

    [Fact]
    public async Task List_ChiTraTheHienTai_BoQuaTheDaThayThe_VaDanhDauCoTaiKhoan()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var reader = await service.CreateAsync(Req());
        await service.IssueCardAsync(reader.MaBanDoc);
        var hienTai = await service.IssueCardAsync(reader.MaBanDoc);
        await service.CreateAsync(Req("Chưa có thẻ", "555"));

        var items = (await service.ListAsync(new ReaderListQuery())).Items;

        Assert.Equal(hienTai.SoThe, items.Single(x => x.MaBanDoc == reader.MaBanDoc).The!.SoThe);
        Assert.Null(items.Single(x => x.HoTen == "Chưa có thẻ").The);
        Assert.All(items, x => Assert.False(x.CoTaiKhoan));
        _ = db;
    }

    [Fact]
    public async Task Get_KemSachDangMuonQuaHanVaPhiChuaTra()
    {
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var homNay = Today(scope);
        var reader = await service.CreateAsync(Req());
        var the = await service.IssueCardAsync(reader.MaBanDoc);

        var nen = await CatalogData.TaoNenAsync(db);
        var sach = await CatalogData.TaoSachAsync(db, nen.MaTheLoai, "Clean Code", soBanSanSang: 3);
        var banSao = await db.BanSaos.Where(b => b.MaDauSach == sach.MaDauSach).OrderBy(b => b.MaBanSao).ToListAsync();
        var thuThu = new NguoiDung { UserName = "tt", NormalizedUserName = "TT", Email = "tt@x.vn", HoTen = "Thủ thư", NgayTao = DateTime.UtcNow };
        db.NguoiDungs.Add(thuThu);
        await db.SaveChangesAsync();

        var phieu = new PhieuMuon
        {
            MaThe = the.MaThe, MaThuThu = thuThu.Id, NgayMuon = DateTime.UtcNow.AddDays(-20), Nguon = NguonPhieuMuon.TaiQuay,
            TrangThai = TrangThaiPhieuMuon.DangMuon,
            ChiTiets =
            [
                new ChiTietPhieuMuon { MaBanSao = banSao[0].MaBanSao, HanTra = homNay.AddDays(3), TrangThai = TrangThaiChiTietMuon.DangMuon },
                new ChiTietPhieuMuon { MaBanSao = banSao[1].MaBanSao, HanTra = homNay.AddDays(-2), TrangThai = TrangThaiChiTietMuon.QuaHan },
                new ChiTietPhieuMuon { MaBanSao = banSao[2].MaBanSao, HanTra = homNay.AddDays(-10), TrangThai = TrangThaiChiTietMuon.DaTra, NgayTra = DateTime.UtcNow },
            ],
        };
        db.PhieuMuons.Add(phieu);
        db.KhoanPhis.AddRange(
            new KhoanPhi { MaBanDoc = reader.MaBanDoc, LoaiPhi = LoaiPhi.TreHan, SoTien = 6000, NgayLap = DateTime.UtcNow.AddDays(-1), TrangThai = TrangThaiPhi.ChuaThanhToan },
            new KhoanPhi { MaBanDoc = reader.MaBanDoc, LoaiPhi = LoaiPhi.MatSach, SoTien = 100_000, NgayLap = DateTime.UtcNow, TrangThai = TrangThaiPhi.ChuaThanhToan },
            new KhoanPhi { MaBanDoc = reader.MaBanDoc, LoaiPhi = LoaiPhi.TreHan, SoTien = 4000, NgayLap = DateTime.UtcNow, TrangThai = TrangThaiPhi.DaThanhToan },
            new KhoanPhi { MaBanDoc = reader.MaBanDoc, LoaiPhi = LoaiPhi.HuHong, SoTien = 9000, NgayLap = DateTime.UtcNow, TrangThai = TrangThaiPhi.Mien });
        await db.SaveChangesAsync();

        var dto = await service.GetAsync(reader.MaBanDoc);

        Assert.Equal(the.SoThe, dto.The!.SoThe);
        Assert.Equal([TrangThaiChiTietMuon.QuaHan, TrangThaiChiTietMuon.DangMuon], dto.DangMuon.Select(x => x.TrangThai)); // hạn sớm trước
        Assert.All(dto.DangMuon, x => Assert.Equal("Clean Code", x.TenSach));
        Assert.Equal(2, dto.PhiChuaTra.Count);
        Assert.Equal(106_000, dto.TongPhiChuaTra);
    }

    // ---------- N+1 ----------

    [Fact]
    public async Task List_VaGet_SoCauLenhSQLKhongPhuThuocSoDong()
    {
        await _host.SeedAsync();
        await using var scope = _host.NewScope();
        var service = scope.ServiceProvider.GetRequiredService<IReaderService>();

        async Task<int> Dem(ReaderListQuery q)
        {
            _host.Commands.Clear();
            var r = await service.ListAsync(q);
            Assert.Equal(Math.Min(q.PageSize, r.TotalItems), r.Items.Count);
            return _host.Commands.Statements.Count;
        }

        var nho = await Dem(new ReaderListQuery { PageSize = 2 });
        var lon = await Dem(new ReaderListQuery { PageSize = 100 });
        var loc = await Dem(new ReaderListQuery { PageSize = 100, Keyword = "Nguyễn", LoaiBanDoc = LoaiBanDoc.SinhVien });

        Assert.Equal(nho, lon);
        Assert.InRange(lon, 2, 3);
        Assert.InRange(loc, 2, 3);

        var anyId = (await service.ListAsync(new ReaderListQuery { PageSize = 1 })).Items[0].MaBanDoc;
        _host.Commands.Clear();
        await service.GetAsync(anyId);
        Assert.Equal(3, _host.Commands.Statements.Count);
    }
}

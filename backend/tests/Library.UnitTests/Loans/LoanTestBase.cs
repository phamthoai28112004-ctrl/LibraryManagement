using Library.Application.Common;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Infrastructure.Persistence;
using Library.UnitTests.Auth;
using Library.UnitTests.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Library.UnitTests.Loans;

/// <summary>Dựng dữ liệu nền (vai trò, admin, thuthu, CauHinh) và các hàm tạo bạn đọc / sách / lượt mượn cho test mượn trả.</summary>
public abstract class LoanTestBase : IAsyncLifetime, IDisposable
{
    protected readonly AuthTestHost Host = new();

    protected int ThuThuId { get; private set; }
    protected int AdminId { get; private set; }
    protected DateOnly Today => Host.Clock.Today;

    private CatalogData.Nen? _nen;
    private int _dem;

    public record Doc(int MaBanDoc, int MaThe, string SoThe, int? MaNguoiDung);

    public async Task InitializeAsync()
    {
        await Host.SeedNenAsync();
        await using var scope = Host.NewScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        ThuThuId = await db.NguoiDungs.Where(x => x.UserName == "thuthu").Select(x => x.Id).SingleAsync();
        AdminId = await db.NguoiDungs.Where(x => x.UserName == "admin").Select(x => x.Id).SingleAsync();
        DangNhapThuThu();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    public void Dispose() => Host.Dispose();

    protected void DangNhapThuThu() => Host.CurrentUser.DangNhap(ThuThuId, Roles.ThuThu);
    protected void DangNhapAdmin() => Host.CurrentUser.DangNhap(AdminId, Roles.Admin);
    protected void DangNhapBanDoc(Doc doc) => Host.CurrentUser.DangNhap(doc.MaNguoiDung!.Value, Roles.BanDoc);

    protected T Service<T>(AsyncServiceScope scope) where T : notnull => scope.ServiceProvider.GetRequiredService<T>();

    protected static AppDbContext Db(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<AppDbContext>();

    /// <summary>Bạn đọc + một thẻ. <paramref name="hetHanSauNgay"/> âm = thẻ đã hết hạn.</summary>
    protected async Task<Doc> TaoBanDocAsync(
        string? ten = null, bool coTaiKhoan = false, TrangThaiThe trangThai = TrangThaiThe.HoatDong,
        int hetHanSauNgay = 365, string? lyDoKhoa = null)
    {
        var n = Interlocked.Increment(ref _dem);
        await using var scope = Host.NewScope();
        var db = Db(scope);

        int? maNguoiDung = null;
        if (coTaiKhoan)
        {
            var user = new NguoiDung
            {
                UserName = $"bd{n}", NormalizedUserName = $"BD{n}", Email = $"bd{n}@x.vn", NormalizedEmail = $"BD{n}@X.VN",
                HoTen = ten ?? $"Bạn đọc {n}", HoatDong = true, NgayTao = Host.Clock.UtcNow,
            };
            db.NguoiDungs.Add(user);
            await db.SaveChangesAsync();
            maNguoiDung = user.Id;
        }

        var banDoc = new BanDoc
        {
            MaNguoiDung = maNguoiDung, HoTen = ten ?? $"Bạn đọc {n}", LoaiBanDoc = LoaiBanDoc.SinhVien,
            SoGiayTo = $"GT{n:D6}", NgayTao = Host.Clock.UtcNow,
        };
        var the = new TheThuVien
        {
            BanDoc = banDoc, SoThe = $"TV{n:D10}", TrangThai = trangThai, LyDoKhoa = lyDoKhoa,
            NgayCap = Today.AddDays(-30), NgayHetHan = Today.AddDays(hetHanSauNgay),
        };
        db.TheThuViens.Add(the);
        await db.SaveChangesAsync();
        return new Doc(banDoc.MaBanDoc, the.MaThe, the.SoThe, maNguoiDung);
    }

    /// <summary>Đầu sách với <paramref name="soBan"/> bản sao SanSang; trả về mã đầu sách và các mã cá biệt.</summary>
    protected async Task<(int MaDauSach, List<string> MaCaBiets)> TaoSachAsync(int soBan = 1, decimal giaBia = 100_000, string? ten = null)
    {
        var n = Interlocked.Increment(ref _dem);
        await using var scope = Host.NewScope();
        var db = Db(scope);
        _nen ??= await CatalogData.TaoNenAsync(db);
        var sach = await CatalogData.TaoSachAsync(db, _nen.MaTheLoai, ten ?? $"Sách mẫu {n}", soBan);
        sach.GiaBia = giaBia;
        await db.SaveChangesAsync();
        var ma = await db.BanSaos.Where(b => b.MaDauSach == sach.MaDauSach).OrderBy(b => b.MaBanSao).Select(b => b.MaCaBiet).ToListAsync();
        return (sach.MaDauSach, ma);
    }

    /// <summary>Ghi thẳng một lượt đang mượn (bản sao → DangMuon) với hạn trả tùy ý. Trả về MaChiTiet.</summary>
    protected async Task<int> GhiDangMuonAsync(
        Doc doc, string maCaBiet, DateOnly hanTra, TrangThaiChiTietMuon trangThai = TrangThaiChiTietMuon.DangMuon,
        byte soLanGiaHan = 0, int? maPhieuMuon = null)
    {
        await using var scope = Host.NewScope();
        var db = Db(scope);
        var banSao = await db.BanSaos.SingleAsync(b => b.MaCaBiet == maCaBiet);
        banSao.TrangThai = TrangThaiBanSao.DangMuon;

        var chiTiet = new ChiTietPhieuMuon
        {
            MaBanSao = banSao.MaBanSao, HanTra = hanTra, TrangThai = trangThai, SoLanGiaHan = soLanGiaHan,
        };
        if (maPhieuMuon is { } pm) chiTiet.MaPhieuMuon = pm;
        else chiTiet.PhieuMuon = new PhieuMuon
        {
            MaThe = doc.MaThe, MaThuThu = ThuThuId, NgayMuon = Host.Clock.UtcNow.AddDays(-20),
            Nguon = NguonPhieuMuon.TaiQuay, TrangThai = TrangThaiPhieuMuon.DangMuon,
        };
        db.ChiTietPhieuMuons.Add(chiTiet);
        await db.SaveChangesAsync();
        return chiTiet.MaChiTiet;
    }

    protected async Task<int> GhiDatTruocAsync(
        Doc doc, int maDauSach, TrangThaiDatTruoc trangThai = TrangThaiDatTruoc.DangCho, DateTime? ngayDat = null, string? giuBanSao = null)
    {
        await using var scope = Host.NewScope();
        var db = Db(scope);
        int? maBanSaoGiu = null;
        if (giuBanSao is not null)
        {
            var b = await db.BanSaos.SingleAsync(x => x.MaCaBiet == giuBanSao);
            b.TrangThai = TrangThaiBanSao.DangGiu;
            maBanSaoGiu = b.MaBanSao;
        }
        var dat = new DatTruoc
        {
            MaBanDoc = doc.MaBanDoc, MaDauSach = maDauSach, NgayDat = ngayDat ?? Host.Clock.UtcNow, TrangThai = trangThai,
            MaBanSaoGiu = maBanSaoGiu, HanGiu = maBanSaoGiu is null ? null : Host.Clock.UtcNow.AddDays(3),
        };
        db.DatTruocs.Add(dat);
        await db.SaveChangesAsync();
        return dat.MaDatTruoc;
    }

    protected async Task GhiPhiAsync(Doc doc, decimal soTien, TrangThaiPhi trangThai = TrangThaiPhi.ChuaThanhToan, LoaiPhi loai = LoaiPhi.TreHan)
    {
        await using var scope = Host.NewScope();
        var db = Db(scope);
        db.KhoanPhis.Add(new KhoanPhi
        {
            MaBanDoc = doc.MaBanDoc, LoaiPhi = loai, SoTien = soTien, NgayLap = Host.Clock.UtcNow, TrangThai = trangThai,
        });
        await db.SaveChangesAsync();
    }

    protected async Task<BanSaoInfo> DocBanSaoAsync(string maCaBiet)
    {
        await using var scope = Host.NewScope();
        var b = await Db(scope).BanSaos.AsNoTracking().SingleAsync(x => x.MaCaBiet == maCaBiet);
        return new BanSaoInfo(b.MaBanSao, b.TrangThai);
    }

    protected record BanSaoInfo(int MaBanSao, TrangThaiBanSao TrangThai);
}

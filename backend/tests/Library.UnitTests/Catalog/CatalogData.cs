using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Catalog;

/// <summary>Dựng nhanh dữ liệu danh mục / mượn trả tối thiểu cho test (ghi thẳng bằng DbContext).</summary>
public static class CatalogData
{
    public record Nen(int MaTheLoai, int MaTheLoai2, int MaNXB, int MaTacGia1, int MaTacGia2, int MaTacGia3);

    public static async Task<Nen> TaoNenAsync(AppDbContext db)
    {
        var tl1 = new TheLoai { TenTheLoai = "Lập trình" };
        var tl2 = new TheLoai { TenTheLoai = "Văn học" };
        var nxb = new NhaXuatBan { TenNXB = "NXB Test" };
        var a1 = new TacGia { TenTacGia = "Robert C. Martin" };
        var a2 = new TacGia { TenTacGia = "Martin Fowler" };
        var a3 = new TacGia { TenTacGia = "Nam Cao" };
        db.AddRange(tl1, tl2, nxb, a1, a2, a3);
        await db.SaveChangesAsync();
        return new Nen(tl1.MaTheLoai, tl2.MaTheLoai, nxb.MaNXB, a1.MaTacGia, a2.MaTacGia, a3.MaTacGia);
    }

    public static async Task<DauSach> TaoSachAsync(
        AppDbContext db, int maTheLoai, string ten, int soBanSanSang = 1, string? isbn = null, int[]? tacGias = null,
        int? maNxb = null, short? nam = null, DateTime? ngayTao = null)
    {
        var sach = new DauSach
        {
            TenSach = ten, ISBN = isbn, MaTheLoai = maTheLoai, MaNXB = maNxb, NamXuatBan = nam, GiaBia = 100_000,
            NgayTao = ngayTao ?? DateTime.UtcNow,
        };
        var thuTu = (byte)0;
        foreach (var a in tacGias ?? [])
            sach.DauSachTacGias.Add(new DauSachTacGia { MaTacGia = a, ThuTu = ++thuTu });
        for (var i = 0; i < soBanSanSang; i++)
            sach.BanSaos.Add(MoiBanSao(db, TrangThaiBanSao.SanSang));
        db.DauSachs.Add(sach);
        await db.SaveChangesAsync();
        return sach;
    }

    private static int _soCaBiet;

    public static BanSao MoiBanSao(AppDbContext db, TrangThaiBanSao trangThai)
        => new()
        {
            MaCaBiet = $"TS{Interlocked.Increment(ref _soCaBiet):D6}", // tiền tố TS để không đụng dải "CB" của CopyService
            TrangThai = trangThai,
            NgayNhap = DateOnly.FromDateTime(DateTime.UtcNow),
        };

    private static int _soNguoiMuon;

    public record NguoiMuon(int MaThe, int MaThuThu, int MaBanDoc);

    public static async Task<NguoiMuon> TaoNguoiMuonAsync(AppDbContext db)
    {
        var thuThu = new NguoiDung { UserName = "tt", NormalizedUserName = "TT", Email = "tt@x.vn", HoTen = "Thủ thư", NgayTao = DateTime.UtcNow };
        var banDoc = new BanDoc { HoTen = "Bạn đọc", LoaiBanDoc = LoaiBanDoc.SinhVien, SoGiayTo = $"TEST{Interlocked.Increment(ref _soNguoiMuon):D6}", NgayTao = DateTime.UtcNow };
        var the = new TheThuVien
        {
            SoThe = $"TS{_soNguoiMuon:D10}", BanDoc = banDoc, TrangThai = TrangThaiThe.HoatDong,
            NgayCap = DateOnly.FromDateTime(DateTime.UtcNow), NgayHetHan = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
        };
        db.AddRange(thuThu, banDoc, the);
        await db.SaveChangesAsync();
        return new NguoiMuon(the.MaThe, thuThu.Id, banDoc.MaBanDoc);
    }

    /// <summary>Một lượt mượn đã trả (không vướng unique index "đang mượn") vào ngày chỉ định.</summary>
    public static async Task GhiMuonAsync(AppDbContext db, NguoiMuon nguoi, int maBanSao, DateTime ngayMuon)
    {
        db.PhieuMuons.Add(new PhieuMuon
        {
            MaThe = nguoi.MaThe, MaThuThu = nguoi.MaThuThu, NgayMuon = ngayMuon, Nguon = NguonPhieuMuon.TaiQuay,
            TrangThai = TrangThaiPhieuMuon.DaTraHet,
            ChiTiets =
            [
                new ChiTietPhieuMuon
                {
                    MaBanSao = maBanSao, HanTra = DateOnly.FromDateTime(ngayMuon.AddDays(14)),
                    NgayTra = ngayMuon.AddDays(3), TrangThai = TrangThaiChiTietMuon.DaTra,
                },
            ],
        });
        await db.SaveChangesAsync();
    }

    public static Task<int> MaBanSaoDauTienAsync(AppDbContext db, int maDauSach)
        => db.BanSaos.Where(x => x.MaDauSach == maDauSach).OrderBy(x => x.MaBanSao).Select(x => x.MaBanSao).FirstAsync();
}

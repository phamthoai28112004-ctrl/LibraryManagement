using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Persistence.Seed;

/// <summary>
/// Seed phiếu mượn (SPEC mục 8): 80 phiếu rải trong 90 ngày gần nhất tính lùi từ <see cref="IClock.Today"/>:
/// trả đúng hạn, trả trễ có phí (đã thu / chưa thu / miễn), đang mượn, đang quá hạn (gồm 1 cuốn của <c>bandoc4</c>).
/// Dữ liệu sinh tất định (Random cố định) và luôn nhất quán: bản sao DangMuon ⇔ có ChiTiet đang mở,
/// cùng một bản sao không bao giờ được mượn chồng thời gian, ngày mượn không sớm hơn ngày cấp thẻ.
/// Idempotent: chỉ seed khi bảng PhieuMuon còn trống.
/// </summary>
public class LoanSeeder(AppDbContext db, ICauHinhService cauHinh, IClock clock, ILogger<LoanSeeder> logger)
{
    private enum Kieu { TraDungHan, TraTreDaThu, TraTreChuaThu, TraTreMien, DangMuon, QuaHan, TraHuHong, MatSach }

    private sealed record Doc(int MaBanDoc, int MaThe, DateOnly NgayCap, string? TenDangNhap);

    private sealed class KeHoach
    {
        public required Doc Doc { get; init; }
        public required Kieu Kieu { get; init; }
        public int SoCuon { get; init; } = 1;
        public int SoNgayTre { get; init; }
        /// <summary>Số ngày tính lùi từ hôm nay đến ngày mượn (sẽ bị chặn bởi ngày cấp thẻ).</summary>
        public int LuiNgay { get; init; }
        public bool DaGiaHan { get; init; }
        /// <summary>Phí hư hỏng / mất sách đã được thu.</summary>
        public bool DaThu { get; init; }
    }

    private const int SoPhieuTraDungHan = 42;
    private const int PhanTramHuHongMau = 50;
    private static readonly string[] LyDoMien = ["Hoàn cảnh khó khăn", "Sách trả muộn do dịch bệnh"];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.PhieuMuons.AnyAsync(cancellationToken)) return;

        var thuThuId = await db.NguoiDungs.Where(x => x.UserName == "thuthu").Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        var adminId = await db.NguoiDungs.Where(x => x.UserName == "admin").Select(x => (int?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (thuThuId is null || adminId is null)
        {
            logger.LogWarning("Seed: thiếu tài khoản admin/thuthu nên bỏ qua seed phiếu mượn.");
            return;
        }

        var docs = await db.BanDocs.AsNoTracking()
            .OrderBy(b => b.MaBanDoc)
            .Select(b => new
            {
                b.MaBanDoc,
                TenDangNhap = b.NguoiDung == null ? null : b.NguoiDung.UserName,
                The = b.TheThuViens.Where(t => t.TrangThai != TrangThaiThe.DaThayThe)
                    .Select(t => new { t.MaThe, t.NgayCap }).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        var tatCa = docs.Where(d => d.The is not null)
            .Select(d => new Doc(d.MaBanDoc, d.The!.MaThe, d.The.NgayCap, d.TenDangNhap)).ToList();
        var banDocTk = tatCa.Where(d => d.TenDangNhap is not null).ToDictionary(d => d.TenDangNhap!);
        var khongTk = tatCa.Where(d => d.TenDangNhap is null).ToList();
        if (!new[] { "bandoc1", "bandoc2", "bandoc3", "bandoc4", "bandoc5" }.All(banDocTk.ContainsKey) || khongTk.Count < 29)
        {
            logger.LogWarning("Seed: chưa có đủ bạn đọc mẫu nên bỏ qua seed phiếu mượn.");
            return;
        }

        var banSaos = await db.BanSaos.Include(b => b.DauSach).OrderBy(b => b.MaBanSao).ToListAsync(cancellationToken);
        if (banSaos.Count < 40)
        {
            logger.LogWarning("Seed: chưa có đủ bản sao nên bỏ qua seed phiếu mượn.");
            return;
        }

        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;
        var rng = new Random(20260101);

        var plans = new List<KeHoach>();

        // --- Đang mượn (còn hạn): 12 phiếu. bandoc1 mượn 2 cuốn chưa gia hạn; bandoc2 đã dùng hết lượt gia hạn.
        plans.Add(new() { Doc = banDocTk["bandoc1"], Kieu = Kieu.DangMuon, SoCuon = 2, LuiNgay = 5 });
        plans.Add(new() { Doc = banDocTk["bandoc2"], Kieu = Kieu.DangMuon, LuiNgay = 8, DaGiaHan = true });
        plans.Add(new() { Doc = banDocTk["bandoc3"], Kieu = Kieu.DangMuon, LuiNgay = 2 });
        int[] luiDangMuon = [0, 1, 3, 4, 6, 7, 9, 12, 13]; // 12–13: sắp đến hạn (còn ≤ 2 ngày)
        for (var i = 0; i < luiDangMuon.Length; i++)
            plans.Add(new() { Doc = khongTk[i], Kieu = Kieu.DangMuon, LuiNgay = luiDangMuon[i], SoCuon = i % 4 == 3 ? 2 : 1 });

        // --- Đang quá hạn: 7 phiếu (bandoc4 + 6 bạn đọc không tài khoản).
        plans.Add(new() { Doc = banDocTk["bandoc4"], Kieu = Kieu.QuaHan, LuiNgay = 25 });
        int[] luiQuaHan = [21, 23, 28, 30, 34, 40];
        for (var i = 0; i < luiQuaHan.Length; i++)
            plans.Add(new() { Doc = khongTk[9 + i], Kieu = Kieu.QuaHan, LuiNgay = luiQuaHan[i] });

        // --- Trả trễ: 4 chưa thu, 2 miễn, 10 đã thu.
        int[] treChuaThu = [3, 5, 9, 12];
        for (var i = 0; i < treChuaThu.Length; i++)
            plans.Add(new() { Doc = khongTk[15 + i], Kieu = Kieu.TraTreChuaThu, SoNgayTre = treChuaThu[i], LuiNgay = rng.Next(30, 85) });
        int[] treMien = [4, 7];
        for (var i = 0; i < treMien.Length; i++)
            plans.Add(new() { Doc = khongTk[19 + i], Kieu = Kieu.TraTreMien, SoNgayTre = treMien[i], LuiNgay = rng.Next(30, 85) });
        int[] treDaThu = [1, 2, 3, 4, 5, 6, 7, 8, 10, 11];
        var docTreDaThu = new[] { banDocTk["bandoc3"], banDocTk["bandoc5"] }.Concat(khongTk.Skip(21).Take(8)).ToList();
        for (var i = 0; i < treDaThu.Length; i++)
            plans.Add(new() { Doc = docTreDaThu[i], Kieu = Kieu.TraTreDaThu, SoNgayTre = treDaThu[i], LuiNgay = rng.Next(30, 85), SoCuon = i % 5 == 4 ? 2 : 1 });

        // --- Hư hỏng và mất sách: đủ các loại phí cho thống kê.
        plans.Add(new() { Doc = khongTk[22], Kieu = Kieu.TraHuHong, LuiNgay = 40, DaThu = true });
        plans.Add(new() { Doc = khongTk[23], Kieu = Kieu.TraHuHong, LuiNgay = 55 });
        plans.Add(new() { Doc = khongTk[24], Kieu = Kieu.MatSach, SoNgayTre = 3, LuiNgay = 70 });

        // --- Trả đúng hạn: bạn đọc nào có thẻ cấp trước ngày mượn thì mượn được (luân phiên).
        var xoay = 0;
        for (var i = 0; i < SoPhieuTraDungHan; i++)
        {
            var lui = rng.Next(14, 91);
            var ngayMuon = homNay.AddDays(-lui);
            Doc doc;
            var thu = 0;
            do doc = tatCa[xoay++ % tatCa.Count];
            while (doc.NgayCap > ngayMuon && ++thu < tatCa.Count);
            plans.Add(new() { Doc = doc, Kieu = Kieu.TraDungHan, LuiNgay = lui, SoCuon = i % 6 == 5 ? 2 : 1 });
        }

        // --- Gán bản sao: phiếu đang mở chọn trước (ưu tiên đầu sách chỉ có 1 bản để demo đặt trước).
        var khoangDung = banSaos.ToDictionary(b => b.MaBanSao, _ => new List<(DateOnly Tu, DateOnly Den)>());
        var motBan = banSaos.GroupBy(b => b.MaDauSach).Where(g => g.Count() == 1).Select(g => g.First()).ToList();
        var daDungMotBan = 0;
        var quay = 0;

        BanSao ChonBanSao(DateOnly tu, DateOnly den, bool uuTienMotBan)
        {
            if (uuTienMotBan && daDungMotBan < motBan.Count)
            {
                var b = motBan[daDungMotBan++];
                khoangDung[b.MaBanSao].Add((tu, den));
                return b;
            }

            for (var thu = 0; thu < banSaos.Count; thu++)
            {
                var b = banSaos[(quay += 37) % banSaos.Count]; // bước nhảy nguyên tố cùng nhau với 311 để rải đều
                if (khoangDung[b.MaBanSao].Any(k => k.Tu <= den && tu <= k.Den)) continue;
                khoangDung[b.MaBanSao].Add((tu, den));
                return b;
            }
            throw new InvalidOperationException("Không còn bản sao trống để seed phiếu mượn.");
        }

        // Phiếu đang mở chọn bản sao trước; hư hỏng/mất chọn sau cùng vì trạng thái bản sao của chúng là trạng thái cuối.
        var thuTu = plans.OrderBy(p => p.Kieu switch
        {
            Kieu.DangMuon or Kieu.QuaHan => 0,
            Kieu.TraHuHong or Kieu.MatSach => 2,
            _ => 1,
        }).ToList();
        var soMotBanCanDung = 6;
        var phieus = 0;
        var phis = 0;

        foreach (var p in thuTu)
        {
            var dangMo = p.Kieu is Kieu.DangMuon or Kieu.QuaHan;
            var lui = Math.Min(p.LuiNgay, homNay.DayNumber - p.Doc.NgayCap.DayNumber); // không mượn trước ngày cấp thẻ
            var ngayMuon = homNay.AddDays(-lui);
            var hanTra0 = ngayMuon.AddDays(quyDinh.SoNgayMuon);
            var daGiaHan = p.DaGiaHan && hanTra0 >= homNay;
            var hanTra = daGiaHan ? hanTra0.AddDays(quyDinh.SoNgayGiaHan) : hanTra0;

            DateOnly? ngayTra = null;
            if (!dangMo)
            {
                ngayTra = p.Kieu == Kieu.TraDungHan
                    ? ngayMuon.AddDays(rng.Next(1, Math.Max(2, quyDinh.SoNgayMuon)))
                    : hanTra0.AddDays(p.SoNgayTre);
                if (ngayTra > homNay) ngayTra = homNay;
            }

            var gioMuon = TimeSpan.FromHours(2 + phieus % 9); // 9h–17h giờ VN
            var phieu = new PhieuMuon
            {
                MaThe = p.Doc.MaThe,
                MaThuThu = thuThuId.Value,
                NgayMuon = VnTime.DauNgayUtc(ngayMuon) + gioMuon,
                Nguon = NguonPhieuMuon.TaiQuay,
                TrangThai = dangMo ? TrangThaiPhieuMuon.DangMuon : TrangThaiPhieuMuon.DaTraHet,
            };

            for (var k = 0; k < p.SoCuon; k++)
            {
                var uuTien = dangMo && p.Kieu == Kieu.DangMuon && soMotBanCanDung > 0 && k == 0;
                if (uuTien) soMotBanCanDung--;
                var khongDungLaiDuoc = p.Kieu is Kieu.TraHuHong or Kieu.MatSach;
                var banSao = ChonBanSao(ngayMuon, khongDungLaiDuoc ? DateOnly.MaxValue : ngayTra ?? DateOnly.MaxValue, uuTien);

                var chiTiet = new ChiTietPhieuMuon
                {
                    BanSao = banSao,
                    HanTra = hanTra,
                    SoLanGiaHan = (byte)(daGiaHan ? 1 : 0),
                };
                if (dangMo)
                {
                    chiTiet.TrangThai = p.Kieu == Kieu.QuaHan ? TrangThaiChiTietMuon.QuaHan : TrangThaiChiTietMuon.DangMuon;
                    banSao.TrangThai = TrangThaiBanSao.DangMuon;
                }
                else if (p.Kieu == Kieu.MatSach)
                {
                    chiTiet.TrangThai = TrangThaiChiTietMuon.Mat;
                    chiTiet.MaThuThuNhan = thuThuId;
                    banSao.TrangThai = TrangThaiBanSao.Mat;
                }
                else
                {
                    var huHong = p.Kieu == Kieu.TraHuHong;
                    chiTiet.TrangThai = TrangThaiChiTietMuon.DaTra;
                    chiTiet.TinhTrangKhiTra = huHong ? TinhTrangKhiTra.HuHong : TinhTrangKhiTra.BinhThuong;
                    chiTiet.NgayTra = VnTime.DauNgayUtc(ngayTra!.Value) + gioMuon;
                    chiTiet.MaThuThuNhan = thuThuId;
                    banSao.TrangThai = huHong ? TrangThaiBanSao.HuHong : TrangThaiBanSao.SanSang;
                }
                if (daGiaHan)
                {
                    chiTiet.GiaHans.Add(new GiaHan
                    {
                        NgayGiaHan = VnTime.DauNgayUtc(ngayMuon.AddDays(Math.Max(1, lui / 2))) + gioMuon,
                        HanTraCu = hanTra0, HanTraMoi = hanTra, MaNguoiThucHien = thuThuId.Value,
                    });
                }
                phieu.ChiTiets.Add(chiTiet);

                if (p.Kieu is Kieu.TraTreDaThu or Kieu.TraTreChuaThu or Kieu.TraTreMien)
                {
                    var soTien = Math.Min(p.SoNgayTre * quyDinh.PhiTreHanMoiNgay, banSao.DauSach.GiaBia);
                    if (soTien > 0)
                    {
                        db.KhoanPhis.Add(TaoPhi(p, chiTiet, soTien, ngayTra!.Value, gioMuon, homNay, thuThuId.Value, adminId.Value, rng));
                        phis++;
                    }
                }
                else if (p.Kieu == Kieu.TraHuHong)
                {
                    var boiThuong = Math.Round(banSao.DauSach.GiaBia * PhanTramHuHongMau / 100m, 0, MidpointRounding.AwayFromZero);
                    db.KhoanPhis.Add(TaoPhiBoiThuong(p, chiTiet, LoaiPhi.HuHong, boiThuong, ngayTra!.Value, gioMuon, thuThuId.Value,
                        $"Bồi thường hư hỏng {PhanTramHuHongMau}% giá bìa, sách {banSao.MaCaBiet}."));
                    phis++;
                }
                else if (p.Kieu == Kieu.MatSach)
                {
                    // QD06: bồi thường 100% giá bìa và phí trễ hạn đến ngày báo mất là hai khoản riêng.
                    var phiTre = Math.Min(p.SoNgayTre * quyDinh.PhiTreHanMoiNgay, banSao.DauSach.GiaBia);
                    db.KhoanPhis.Add(TaoPhiBoiThuong(p, chiTiet, LoaiPhi.MatSach, banSao.DauSach.GiaBia, ngayTra!.Value, gioMuon, thuThuId.Value,
                        $"Bồi thường mất sách {banSao.MaCaBiet} (100% giá bìa)."));
                    db.KhoanPhis.Add(TaoPhiBoiThuong(p, chiTiet, LoaiPhi.TreHan, phiTre, ngayTra!.Value, gioMuon, thuThuId.Value,
                        $"Trễ hạn {p.SoNgayTre} ngày đến ngày báo mất, sách {banSao.MaCaBiet}."));
                    phis += 2;
                }
            }

            db.PhieuMuons.Add(phieu);
            phieus++;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seed: đã thêm {SoPhieu} phiếu mượn và {SoPhi} khoản phí.", phieus, phis);
    }

    private static KhoanPhi TaoPhiBoiThuong(
        KeHoach p, ChiTietPhieuMuon chiTiet, LoaiPhi loai, decimal soTien, DateOnly ngayLap, TimeSpan gio, int thuThuId, string ghiChu)
    {
        var thoiDiem = VnTime.DauNgayUtc(ngayLap) + gio;
        return new KhoanPhi
        {
            MaBanDoc = p.Doc.MaBanDoc,
            ChiTiet = chiTiet,
            LoaiPhi = loai,
            SoTien = soTien,
            NgayLap = thoiDiem,
            TrangThai = p.DaThu ? TrangThaiPhi.DaThanhToan : TrangThaiPhi.ChuaThanhToan,
            NgayThanhToan = p.DaThu ? thoiDiem : null,
            MaThuThuThu = p.DaThu ? thuThuId : null,
            GhiChu = ghiChu,
        };
    }

    private static KhoanPhi TaoPhi(
        KeHoach p, ChiTietPhieuMuon chiTiet, decimal soTien, DateOnly ngayTra, TimeSpan gio, DateOnly homNay,
        int thuThuId, int adminId, Random rng)
    {
        var phi = new KhoanPhi
        {
            MaBanDoc = p.Doc.MaBanDoc,
            ChiTiet = chiTiet,
            LoaiPhi = LoaiPhi.TreHan,
            SoTien = soTien,
            NgayLap = VnTime.DauNgayUtc(ngayTra) + gio,
            TrangThai = TrangThaiPhi.ChuaThanhToan,
            GhiChu = $"Trả trễ {p.SoNgayTre} ngày.",
        };

        switch (p.Kieu)
        {
            case Kieu.TraTreDaThu:
                var ngayThu = ngayTra.AddDays(rng.Next(0, 3));
                if (ngayThu > homNay) ngayThu = homNay;
                phi.TrangThai = TrangThaiPhi.DaThanhToan;
                phi.NgayThanhToan = VnTime.DauNgayUtc(ngayThu) + gio;
                phi.MaThuThuThu = thuThuId;
                break;
            case Kieu.TraTreMien:
                phi.TrangThai = TrangThaiPhi.Mien;
                phi.MaThuThuThu = adminId;
                phi.GhiChu = $"Miễn phí: {LyDoMien[p.SoNgayTre % LyDoMien.Length]}";
                break;
        }
        return phi;
    }
}

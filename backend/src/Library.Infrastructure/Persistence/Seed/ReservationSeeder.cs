using Library.Application.Abstractions;
using Library.Application.Features.Admin;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Persistence.Seed;

/// <summary>
/// Seed đặt trước và yêu cầu mượn ở đủ trạng thái (SPEC mục 8), kèm vài thông báo mẫu.
/// Chỉ bạn đọc có tài khoản mới thao tác được hai chức năng này nên dữ liệu mẫu chỉ dùng bạn đọc có tài khoản.
/// Luôn nhất quán: DatTruoc DangCho chỉ ở đầu sách không còn bản SanSang; bản sao DangGiu ⇔ có đúng một lượt giữ đang hoạt động.
/// Idempotent: chỉ seed khi hai bảng còn trống.
/// </summary>
public class ReservationSeeder(AppDbContext db, ICauHinhService cauHinh, IClock clock, ILogger<ReservationSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        if (await db.DatTruocs.AnyAsync(cancellationToken) || await db.YeuCauMuons.AnyAsync(cancellationToken)) return;

        var banDocs = await db.BanDocs.AsNoTracking()
            .Where(b => b.NguoiDung != null)
            .Select(b => new { b.MaBanDoc, TenDangNhap = b.NguoiDung!.UserName!, MaNguoiDung = b.MaNguoiDung!.Value })
            .ToDictionaryAsync(b => b.TenDangNhap, cancellationToken);
        if (!new[] { "bandoc1", "bandoc2", "bandoc3", "bandoc4" }.All(banDocs.ContainsKey))
        {
            logger.LogWarning("Seed: chưa có đủ bạn đọc mẫu nên bỏ qua seed đặt trước.");
            return;
        }

        var banSaos = await db.BanSaos.OrderBy(b => b.MaBanSao).ToListAsync(cancellationToken);
        var theoDauSach = banSaos.GroupBy(b => b.MaDauSach).ToList();
        var nguoiMuonTheoBanSao = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.TrangThai == TrangThaiChiTietMuon.DangMuon || c.TrangThai == TrangThaiChiTietMuon.QuaHan)
            .Select(c => new { c.MaBanSao, c.PhieuMuon.TheThuVien.BanDoc.MaNguoiDung })
            .ToDictionaryAsync(c => c.MaBanSao, c => c.MaNguoiDung, cancellationToken);

        // Đầu sách một bản đang được bạn đọc không tài khoản mượn: bạn đọc mẫu vẫn còn gia hạn được sách của mình.
        var dauHetSach = theoDauSach
            .Where(g => g.Count() == 1 && g.First().TrangThai == TrangThaiBanSao.DangMuon
                        && nguoiMuonTheoBanSao.TryGetValue(g.First().MaBanSao, out var nguoiMuon) && nguoiMuon is null)
            .Select(g => g.Key).ToList();
        var banDuyNhatTrong = theoDauSach
            .Where(g => g.Count() == 1 && g.First().TrangThai == TrangThaiBanSao.SanSang)
            .Select(g => g.First()).ToList();
        var banConNhieu = theoDauSach
            .Where(g => g.Count(b => b.TrangThai == TrangThaiBanSao.SanSang) >= 2)
            .Select(g => g.First(b => b.TrangThai == TrangThaiBanSao.SanSang)).ToList();

        // Phiếu đã trả một cuốn của bạn đọc có tài khoản: làm lịch sử cho DatTruoc HoanTat / YeuCauMuon DaNhan.
        var phieuDaTra = await db.PhieuMuons
            .Include(p => p.ChiTiets).ThenInclude(c => c.BanSao)
            .Include(p => p.TheThuVien)
            .Where(p => p.TrangThai == TrangThaiPhieuMuon.DaTraHet && p.Nguon == NguonPhieuMuon.TaiQuay
                        && p.TheThuVien.BanDoc.MaNguoiDung != null
                        && p.ChiTiets.Count == 1 && p.ChiTiets.All(c => c.TrangThai == TrangThaiChiTietMuon.DaTra))
            .OrderBy(p => p.MaPhieuMuon)
            .ToListAsync(cancellationToken);
        var phieuDangMo = await db.PhieuMuons
            .Include(p => p.ChiTiets).ThenInclude(c => c.BanSao)
            .Include(p => p.TheThuVien)
            .Where(p => p.TrangThai == TrangThaiPhieuMuon.DangMuon && p.TheThuVien.BanDoc.NguoiDung!.UserName == "bandoc3" && p.ChiTiets.Count == 1)
            .OrderBy(p => p.MaPhieuMuon)
            .FirstOrDefaultAsync(cancellationToken);

        if (dauHetSach.Count < 3 || banDuyNhatTrong.Count < 2 || banConNhieu.Count < 4 || phieuDaTra.Count < 3 || phieuDangMo is null)
        {
            logger.LogWarning("Seed: chưa có đủ phiếu mượn và bản sao phù hợp nên bỏ qua seed đặt trước.");
            return;
        }

        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var bayGio = clock.UtcNow;
        var homNay = clock.Today;
        int Doc(string ten) => banDocs[ten].MaBanDoc;

        // --- Đang chờ: đầu sách đầu tiên có hàng chờ 3 người để demo vị trí và chặn gia hạn.
        ThemDatTruoc(Doc("bandoc1"), dauHetSach[0], bayGio.AddDays(-5));
        ThemDatTruoc(Doc("bandoc2"), dauHetSach[0], bayGio.AddDays(-3));
        ThemDatTruoc(Doc("bandoc3"), dauHetSach[0], bayGio.AddDays(-1));
        ThemDatTruoc(Doc("bandoc3"), dauHetSach[1], bayGio.AddDays(-4));
        ThemDatTruoc(Doc("bandoc2"), dauHetSach[2], bayGio.AddDays(-2));

        // --- Đang giữ sách: bản sao đã trả về và đang chờ người đặt đến nhận.
        var hanGiu = bayGio.AddDays(quyDinh.SoNgayGiuDatTruoc);
        var banGiu1 = banDuyNhatTrong[0];
        var banGiu2 = banDuyNhatTrong[1];
        banGiu1.TrangThai = TrangThaiBanSao.DangGiu;
        banGiu2.TrangThai = TrangThaiBanSao.DangGiu;
        ThemDatTruoc(Doc("bandoc1"), banGiu1.MaDauSach, bayGio.AddDays(-9), TrangThaiDatTruoc.DangGiuSach, banGiu1.MaBanSao, hanGiu);
        ThemDatTruoc(Doc("bandoc4"), banGiu2.MaDauSach, bayGio.AddDays(-7), TrangThaiDatTruoc.DangGiuSach, banGiu2.MaBanSao, hanGiu);

        // --- Lịch sử đặt trước.
        var phieuHoanTat = phieuDaTra[0];
        var banHoanTat = phieuHoanTat.ChiTiets.Single().BanSao;
        ThemDatTruoc(phieuHoanTat.TheThuVien.MaBanDoc, banHoanTat.MaDauSach, phieuHoanTat.NgayMuon.AddDays(-4),
            TrangThaiDatTruoc.HoanTat, banHoanTat.MaBanSao, phieuHoanTat.NgayMuon.AddDays(1));
        ThemDatTruoc(Doc("bandoc1"), banConNhieu[3].MaDauSach, bayGio.AddDays(-20), TrangThaiDatTruoc.DaHuy);
        ThemDatTruoc(Doc("bandoc2"), banConNhieu[2].MaDauSach, bayGio.AddDays(-16), TrangThaiDatTruoc.HetHan,
            banConNhieu[2].MaBanSao, bayGio.AddDays(-10));

        // --- Yêu cầu mượn chờ nhận: giữ một bản, đầu sách vẫn còn bản khác.
        var hanNhan = bayGio.AddDays(quyDinh.SoNgayNhanYeuCauMuon);
        banConNhieu[0].TrangThai = TrangThaiBanSao.DangGiu;
        banConNhieu[1].TrangThai = TrangThaiBanSao.DangGiu;
        ThemYeuCau(Doc("bandoc1"), banConNhieu[0].MaBanSao, bayGio.AddHours(-6), hanNhan, TrangThaiYeuCauMuon.ChoNhan);
        ThemYeuCau(Doc("bandoc2"), banConNhieu[1].MaBanSao, bayGio.AddHours(-20), hanNhan, TrangThaiYeuCauMuon.ChoNhan);

        // --- Lịch sử yêu cầu mượn: phiếu thật được đổi sang nguồn trực tuyến.
        foreach (var phieu in new[] { phieuDaTra[1], phieuDaTra[2], phieuDangMo })
        {
            phieu.Nguon = NguonPhieuMuon.TrucTuyen;
            var ngayYeuCau = phieu.NgayMuon.AddDays(-1);
            var yeuCau = ThemYeuCau(phieu.TheThuVien.MaBanDoc, phieu.ChiTiets.Single().MaBanSao, ngayYeuCau,
                ngayYeuCau.AddDays(quyDinh.SoNgayNhanYeuCauMuon), TrangThaiYeuCauMuon.DaNhan);
            yeuCau.PhieuMuon = phieu;
        }
        ThemYeuCau(Doc("bandoc3"), banConNhieu[2].MaBanSao, bayGio.AddDays(-12), bayGio.AddDays(-10), TrangThaiYeuCauMuon.DaHuy);
        ThemYeuCau(Doc("bandoc2"), banConNhieu[3].MaBanSao, bayGio.AddDays(-25), bayGio.AddDays(-23), TrangThaiYeuCauMuon.HetHan);

        // --- Thông báo đã phát sinh trước đó (các thông báo mới do nghiệp vụ và tác vụ nền tạo).
        db.ThongBaos.AddRange(
            new ThongBao
            {
                MaNguoiDung = banDocs["bandoc1"].MaNguoiDung,
                TieuDe = "Sách đặt trước đã sẵn sàng",
                NoiDung = $"Sách bạn đặt trước đã có và được giữ cho bạn đến hết ngày {homNay.AddDays(quyDinh.SoNgayGiuDatTruoc):dd/MM/yyyy}. Vui lòng đến thư viện nhận sách.",
                NgayTao = bayGio.AddHours(-2),
            },
            new ThongBao
            {
                MaNguoiDung = banDocs["bandoc1"].MaNguoiDung,
                TieuDe = "Chào mừng đến với thư viện",
                NoiDung = "Bạn có thể tra cứu, đặt trước và đăng ký mượn sách trực tuyến.",
                DaDoc = true,
                NgayTao = bayGio.AddDays(-15),
            },
            new ThongBao
            {
                MaNguoiDung = banDocs["bandoc4"].MaNguoiDung,
                TieuDe = "Sách đã quá hạn",
                NoiDung = "Bạn đang có sách quá hạn trả. Vui lòng trả sách sớm để tránh phát sinh thêm phí.",
                NgayTao = bayGio.AddDays(-1),
            });

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seed: đã thêm đặt trước, yêu cầu mượn và thông báo mẫu.");
    }

    private void ThemDatTruoc(
        int maBanDoc, int maDauSach, DateTime ngayDat, TrangThaiDatTruoc trangThai = TrangThaiDatTruoc.DangCho,
        int? maBanSaoGiu = null, DateTime? hanGiu = null)
        => db.DatTruocs.Add(new DatTruoc
        {
            MaBanDoc = maBanDoc, MaDauSach = maDauSach, NgayDat = ngayDat, TrangThai = trangThai,
            MaBanSaoGiu = maBanSaoGiu, HanGiu = hanGiu,
        });

    private YeuCauMuon ThemYeuCau(int maBanDoc, int maBanSao, DateTime ngayYeuCau, DateTime hanNhan, TrangThaiYeuCauMuon trangThai)
    {
        var yeuCau = new YeuCauMuon { MaBanDoc = maBanDoc, MaBanSao = maBanSao, NgayYeuCau = ngayYeuCau, HanNhan = hanNhan, TrangThai = trangThai };
        db.YeuCauMuons.Add(yeuCau);
        return yeuCau;
    }
}

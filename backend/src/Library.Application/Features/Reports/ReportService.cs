using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Fees;
using Library.Application.Features.Reports.Dtos;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Library.Application.Features.Reports;

public class ReportService(
    IAppDbContext db,
    ICauHinhService cauHinh,
    IClock clock,
    IFeeService feeService,
    IExcelExporter excel) : IReportService
{
    private const int SoNgayMacDinh = 30;

    // Báo cáo theo kỳ sinh đủ từng ngày trong khoảng, nên phải chặn khoảng quá lớn.
    private const int SoNgayToiDa = 1830;

    private const string GroupByThang = "month";

    private sealed record DongQuaHan(
        int MaChiTiet, int MaPhieuMuon, string MaCaBiet, int MaDauSach, string TenSach, decimal GiaBia,
        int MaBanDoc, string HoTen, string SoThe, string? SoDienThoai, DateTime NgayMuon, DateOnly HanTra);

    public async Task<IReadOnlyList<LuotMuonTheoKyDto>> LoansAsync(LoanReportQuery query, CancellationToken cancellationToken = default)
    {
        var (tu, den) = LayKhoang(query);
        return await DemLuotMuonAsync(tu, den, query.GroupBy, cancellationToken);
    }

    public async Task<IReadOnlyList<BaoCaoSachMuonNhieuDto>> TopBooksAsync(TopBooksReportQuery query, CancellationToken cancellationToken = default)
    {
        var (tu, den) = LayKhoang(query);
        return await LayTopSachAsync(tu, den, query.Top, cancellationToken);
    }

    public async Task<PagedResult<BaoCaoQuaHanDto>> OverdueAsync(PagingQuery query, CancellationToken cancellationToken = default)
    {
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var trang = await PagedResult<DongQuaHan>.CreateAsync(TruyVanQuaHan(), query, cancellationToken);
        return new PagedResult<BaoCaoQuaHanDto>
        {
            Items = trang.Items.Select(d => ToDto(d, quyDinh)).ToList(),
            Page = trang.Page,
            PageSize = trang.PageSize,
            TotalItems = trang.TotalItems,
        };
    }

    public async Task<BaoCaoPhiDto> FeesAsync(ReportRangeQuery query, CancellationToken cancellationToken = default)
    {
        var (tu, den) = LayKhoang(query);
        var tuUtc = VnTime.DauNgayUtc(tu);
        var denUtc = VnTime.CuoiNgayUtc(den);

        var tong = await db.KhoanPhis.AsNoTracking()
            .Where(f => f.NgayLap >= tuUtc && f.NgayLap < denUtc)
            .GroupBy(f => new { f.LoaiPhi, f.TrangThai })
            .Select(g => new { g.Key.LoaiPhi, g.Key.TrangThai, SoTien = g.Sum(f => f.SoTien) })
            .ToListAsync(cancellationToken);

        decimal Tong(LoaiPhi loai, TrangThaiPhi trangThai)
            => tong.Where(x => x.LoaiPhi == loai && x.TrangThai == trangThai).Sum(x => x.SoTien);

        var theoLoai = Enum.GetValues<LoaiPhi>()
            .Select(l => new BaoCaoPhiTheoLoaiDto(
                l, Tong(l, TrangThaiPhi.DaThanhToan), Tong(l, TrangThaiPhi.ChuaThanhToan), Tong(l, TrangThaiPhi.Mien)))
            .ToList();

        return new BaoCaoPhiDto(theoLoai, theoLoai.Sum(x => x.DaThu), theoLoai.Sum(x => x.ChuaThu), theoLoai.Sum(x => x.Mien));
    }

    public async Task<DashboardDto> DashboardAsync(CancellationToken cancellationToken = default)
    {
        var homNay = clock.Today;

        var tongDauSach = await db.DauSachs.AsNoTracking().CountAsync(d => !d.DaXoa, cancellationToken);
        var tongBanSao = await db.BanSaos.AsNoTracking().CountAsync(b => !b.DauSach.DaXoa && b.TrangThai != TrangThaiBanSao.ThanhLy, cancellationToken);
        var tongBanDoc = await db.BanDocs.AsNoTracking().CountAsync(cancellationToken);
        var soPhieuDangMuon = await db.PhieuMuons.AsNoTracking().CountAsync(p => p.TrangThai == TrangThaiPhieuMuon.DangMuon, cancellationToken);
        var soCuonQuaHan = await db.ChiTietPhieuMuons.AsNoTracking().CountAsync(
            c => c.TrangThai == TrangThaiChiTietMuon.QuaHan || (c.TrangThai == TrangThaiChiTietMuon.DangMuon && c.HanTra < homNay),
            cancellationToken);
        var phiChuaThu = await db.KhoanPhis.AsNoTracking()
            .Where(f => f.TrangThai == TrangThaiPhi.ChuaThanhToan)
            .SumAsync(f => (decimal?)f.SoTien, cancellationToken) ?? 0;

        var luotMuon = await DemLuotMuonAsync(homNay.AddDays(-(SoNgayMacDinh - 1)), homNay, null, cancellationToken);

        return new DashboardDto(tongDauSach, tongBanSao, tongBanDoc, soPhieuDangMuon, soCuonQuaHan, phiChuaThu, luotMuon);
    }

    public async Task<FileExcelDto> ExportAsync(ReportExportQuery query, CancellationToken cancellationToken = default)
    {
        var (tu, den) = LayKhoang(query);
        var phuDe = $"Từ {tu:dd/MM/yyyy} đến {den:dd/MM/yyyy}";

        var bang = query.Type switch
        {
            "loans" => BangLuotMuon(await DemLuotMuonAsync(tu, den, query.GroupBy, cancellationToken), phuDe),
            "top-books" => BangTopSach(await LayTopSachAsync(tu, den, query.Top, cancellationToken), phuDe),
            "overdue" => await BangQuaHanAsync(cancellationToken),
            "fees" => BangPhi(await FeesAsync(query, cancellationToken), phuDe),
            _ => throw new BusinessRuleException("Loại báo cáo không hợp lệ."),
        };

        return new FileExcelDto(excel.Xuat(bang), $"bao-cao-{query.Type}-{clock.Today:yyyyMMdd}.xlsx");
    }

    // ---------------- Truy vấn dùng chung ----------------

    private (DateOnly Tu, DateOnly Den) LayKhoang(ReportRangeQuery query)
    {
        var den = query.To ?? clock.Today;
        var tu = query.From ?? den.AddDays(-(SoNgayMacDinh - 1));
        if (tu > den) throw new BusinessRuleException("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
        if (den.DayNumber - tu.DayNumber >= SoNgayToiDa) throw new BusinessRuleException("Khoảng thời gian báo cáo tối đa 5 năm.");
        return (tu, den);
    }

    private async Task<IReadOnlyList<LuotMuonTheoKyDto>> DemLuotMuonAsync(DateOnly tu, DateOnly den, string? groupBy, CancellationToken cancellationToken)
    {
        var tuUtc = VnTime.DauNgayUtc(tu);
        var denUtc = VnTime.CuoiNgayUtc(den);

        var theoNgay = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.NgayMuon >= tuUtc && c.PhieuMuon.NgayMuon < denUtc)
            .GroupBy(c => c.PhieuMuon.NgayMuon.AddHours(VnTime.OffsetHours).Date)
            .Select(g => new { Ngay = g.Key, SoLuot = g.Count() })
            .ToDictionaryAsync(x => DateOnly.FromDateTime(x.Ngay), x => x.SoLuot, cancellationToken);

        var ketQua = new List<LuotMuonTheoKyDto>();
        if (groupBy == GroupByThang)
        {
            for (var thang = new DateOnly(tu.Year, tu.Month, 1); thang <= den; thang = thang.AddMonths(1))
            {
                var soLuot = theoNgay.Where(x => x.Key.Year == thang.Year && x.Key.Month == thang.Month).Sum(x => x.Value);
                ketQua.Add(new LuotMuonTheoKyDto(thang.ToString("yyyy-MM"), soLuot));
            }
        }
        else
        {
            for (var ngay = tu; ngay <= den; ngay = ngay.AddDays(1))
                ketQua.Add(new LuotMuonTheoKyDto(ngay.ToString("yyyy-MM-dd"), theoNgay.GetValueOrDefault(ngay)));
        }
        return ketQua;
    }

    private async Task<IReadOnlyList<BaoCaoSachMuonNhieuDto>> LayTopSachAsync(DateOnly tu, DateOnly den, int top, CancellationToken cancellationToken)
    {
        var tuUtc = VnTime.DauNgayUtc(tu);
        var denUtc = VnTime.CuoiNgayUtc(den);

        var dong = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.PhieuMuon.NgayMuon >= tuUtc && c.PhieuMuon.NgayMuon < denUtc)
            .GroupBy(c => new { c.BanSao.MaDauSach, c.BanSao.DauSach.TenSach, c.BanSao.DauSach.ISBN, c.BanSao.DauSach.TheLoai.TenTheLoai })
            .Select(g => new { g.Key.MaDauSach, g.Key.TenSach, g.Key.ISBN, g.Key.TenTheLoai, SoLuot = g.Count() })
            .OrderByDescending(x => x.SoLuot).ThenBy(x => x.MaDauSach)
            .Take(top)
            .ToListAsync(cancellationToken);

        return dong.Select(x => new BaoCaoSachMuonNhieuDto(x.MaDauSach, x.TenSach, x.ISBN, x.TenTheLoai, x.SoLuot)).ToList();
    }

    private IQueryable<DongQuaHan> TruyVanQuaHan()
    {
        var homNay = clock.Today;
        return db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.TrangThai == TrangThaiChiTietMuon.QuaHan || (c.TrangThai == TrangThaiChiTietMuon.DangMuon && c.HanTra < homNay))
            .OrderBy(c => c.HanTra).ThenBy(c => c.MaChiTiet)
            .Select(c => new DongQuaHan(
                c.MaChiTiet, c.MaPhieuMuon, c.BanSao.MaCaBiet, c.BanSao.MaDauSach, c.BanSao.DauSach.TenSach, c.BanSao.DauSach.GiaBia,
                c.PhieuMuon.TheThuVien.MaBanDoc, c.PhieuMuon.TheThuVien.BanDoc.HoTen, c.PhieuMuon.TheThuVien.SoThe,
                c.PhieuMuon.TheThuVien.BanDoc.SoDienThoai, c.PhieuMuon.NgayMuon, c.HanTra));
    }

    private BaoCaoQuaHanDto ToDto(DongQuaHan d, QuyDinh quyDinh)
    {
        var homNay = clock.Today;
        return new BaoCaoQuaHanDto(
            d.MaChiTiet, d.MaPhieuMuon, d.MaCaBiet, d.MaDauSach, d.TenSach, d.MaBanDoc, d.HoTen, d.SoThe, d.SoDienThoai,
            d.NgayMuon, d.HanTra,
            feeService.TinhSoNgayTre(d.HanTra, homNay),
            feeService.TinhPhiTreHan(d.HanTra, homNay, d.GiaBia, quyDinh));
    }

    // ---------------- Bảng Excel ----------------

    private static BangExcel BangLuotMuon(IReadOnlyList<LuotMuonTheoKyDto> dong, string phuDe)
        => new("Luot muon", "Báo cáo lượt mượn", phuDe,
            [new CotExcel("Kỳ"), new CotExcel("Số lượt mượn")],
            dong.Select(x => (IReadOnlyList<object?>)[x.Ky, x.SoLuot]).ToList());

    private static BangExcel BangTopSach(IReadOnlyList<BaoCaoSachMuonNhieuDto> dong, string phuDe)
        => new("Sach muon nhieu", "Báo cáo sách mượn nhiều", phuDe,
            [new CotExcel("STT", 8), new CotExcel("Tên sách", 50), new CotExcel("ISBN", 20), new CotExcel("Thể loại", 25), new CotExcel("Số lượt mượn", 15)],
            dong.Select((x, i) => (IReadOnlyList<object?>)[i + 1, x.TenSach, x.ISBN, x.TenTheLoai, x.SoLuotMuon]).ToList());

    private async Task<BangExcel> BangQuaHanAsync(CancellationToken cancellationToken)
    {
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var dong = (await TruyVanQuaHan().ToListAsync(cancellationToken)).Select(d => ToDto(d, quyDinh));

        return new BangExcel("Qua han", "Báo cáo sách quá hạn", $"Tính đến {clock.Today:dd/MM/yyyy}",
            [
                new CotExcel("Mã cá biệt", 14), new CotExcel("Tên sách", 50), new CotExcel("Bạn đọc", 28), new CotExcel("Số thẻ", 16),
                new CotExcel("Điện thoại", 14), new CotExcel("Ngày mượn", 13), new CotExcel("Hạn trả", 13),
                new CotExcel("Số ngày trễ", 12), new CotExcel("Phí dự kiến", 14),
            ],
            dong.Select(x => (IReadOnlyList<object?>)
            [
                x.MaCaBiet, x.TenSach, x.HoTenBanDoc, x.SoThe, x.SoDienThoai, VnTime.NgayVn(x.NgayMuon), x.HanTra, x.SoNgayTre, x.PhiTreHanDuKien,
            ]).ToList());
    }

    private static BangExcel BangPhi(BaoCaoPhiDto baoCao, string phuDe)
    {
        var dong = baoCao.TheoLoai
            .Select(x => (IReadOnlyList<object?>)[TenLoaiPhi(x.LoaiPhi), x.DaThu, x.ChuaThu, x.Mien])
            .Append(["Tổng cộng", baoCao.TongDaThu, baoCao.TongChuaThu, baoCao.TongMien])
            .ToList();

        return new BangExcel("Phi", "Báo cáo phí", phuDe,
            [new CotExcel("Loại phí", 20), new CotExcel("Đã thu"), new CotExcel("Chưa thu"), new CotExcel("Miễn")],
            dong);
    }

    private static string TenLoaiPhi(LoaiPhi loai) => loai switch
    {
        LoaiPhi.TreHan => "Trễ hạn",
        LoaiPhi.HuHong => "Hư hỏng",
        LoaiPhi.MatSach => "Mất sách",
        _ => loai.ToString(),
    };
}

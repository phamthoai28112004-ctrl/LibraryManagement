using ClosedXML.Excel;
using Library.Application.Common;
using Library.Application.Features.Reports;
using Library.Application.Features.Reports.Dtos;
using Library.Application.Features.Reports.Validators;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Library.Domain.Exceptions;
using Library.UnitTests.Loans;
using Microsoft.EntityFrameworkCore;

namespace Library.UnitTests.Reports;

public class ReportServiceTests : LoanTestBase
{
    // 10h ngày 09/11/2026 giờ Việt Nam.
    private static readonly DateTime BayGio = new(2026, 11, 9, 3, 0, 0, DateTimeKind.Utc);

    public ReportServiceTests() => Host.Clock.UtcNow = BayGio;

    private async Task<T> GoiAsync<T>(Func<IReportService, Task<T>> goi)
    {
        await using var scope = Host.NewScope();
        return await goi(Service<IReportService>(scope));
    }

    /// <summary>Ghi một lượt mượn đã trả tại thời điểm tùy ý (không vướng unique index "đang mượn" nên một bản sao mượn được nhiều lần).</summary>
    private async Task GhiLuotMuonAsync(Doc doc, string maCaBiet, DateTime ngayMuonUtc)
    {
        var banSao = await DocBanSaoAsync(maCaBiet);
        await using var scope = Host.NewScope();
        var db = Db(scope);
        db.PhieuMuons.Add(new PhieuMuon
        {
            MaThe = doc.MaThe, MaThuThu = ThuThuId, NgayMuon = ngayMuonUtc,
            Nguon = NguonPhieuMuon.TaiQuay, TrangThai = TrangThaiPhieuMuon.DaTraHet,
            ChiTiets =
            {
                new ChiTietPhieuMuon
                {
                    MaBanSao = banSao.MaBanSao, HanTra = VnTime.NgayVn(ngayMuonUtc).AddDays(14),
                    NgayTra = ngayMuonUtc.AddDays(1), TrangThai = TrangThaiChiTietMuon.DaTra,
                },
            },
        });
        await db.SaveChangesAsync();
    }

    private static readonly DateOnly HomNay = new(2026, 11, 9);

    // ---------------- Lượt mượn ----------------

    [Fact]
    public async Task Loans_theo_ngay_du_moi_ngay_trong_khoang_va_lay_ngay_Viet_Nam()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        // 00:30 ngày 09/11 giờ VN, nhưng vẫn là 08/11 theo UTC.
        await GhiLuotMuonAsync(doc, ma[0], new DateTime(2026, 11, 8, 17, 30, 0, DateTimeKind.Utc));
        // 23:30 ngày 07/11 giờ VN.
        await GhiLuotMuonAsync(doc, ma[0], new DateTime(2026, 11, 7, 16, 30, 0, DateTimeKind.Utc));

        var ketQua = await GoiAsync(s => s.LoansAsync(new LoanReportQuery { From = HomNay.AddDays(-2), To = HomNay }));

        Assert.Equal(
            [new LuotMuonTheoKyDto("2026-11-07", 1), new LuotMuonTheoKyDto("2026-11-08", 0), new LuotMuonTheoKyDto("2026-11-09", 1)],
            ketQua);
    }

    [Fact]
    public async Task Loans_khong_tinh_luot_ngoai_khoang_theo_gio_Viet_Nam()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        // 23:59 ngày 08/11 giờ VN, ngay trước khoảng.
        await GhiLuotMuonAsync(doc, ma[0], new DateTime(2026, 11, 8, 16, 59, 0, DateTimeKind.Utc));

        var ketQua = await GoiAsync(s => s.LoansAsync(new LoanReportQuery { From = HomNay, To = HomNay }));

        Assert.Equal([new LuotMuonTheoKyDto("2026-11-09", 0)], ketQua);
    }

    [Fact]
    public async Task Loans_theo_thang_cong_don_va_du_moi_thang()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await GhiLuotMuonAsync(doc, ma[0], new DateTime(2026, 9, 3, 3, 0, 0, DateTimeKind.Utc));
        await GhiLuotMuonAsync(doc, ma[0], new DateTime(2026, 9, 20, 3, 0, 0, DateTimeKind.Utc));
        await GhiLuotMuonAsync(doc, ma[0], new DateTime(2026, 11, 1, 3, 0, 0, DateTimeKind.Utc));

        var ketQua = await GoiAsync(s => s.LoansAsync(new LoanReportQuery
        {
            From = new DateOnly(2026, 9, 2), To = HomNay, GroupBy = "month",
        }));

        Assert.Equal(
            [new LuotMuonTheoKyDto("2026-09", 2), new LuotMuonTheoKyDto("2026-10", 0), new LuotMuonTheoKyDto("2026-11", 1)],
            ketQua);
    }

    [Fact]
    public async Task Loans_moi_cuon_trong_phieu_la_mot_luot()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(soBan: 2);
        var thu1 = await GhiDangMuonAsync(doc, ma[0], HomNay.AddDays(5));

        int maPhieu;
        await using (var scope = Host.NewScope())
        {
            var db = Db(scope);
            var chiTiet = await db.ChiTietPhieuMuons.Include(c => c.PhieuMuon).SingleAsync(c => c.MaChiTiet == thu1);
            chiTiet.PhieuMuon.NgayMuon = BayGio;
            maPhieu = chiTiet.MaPhieuMuon;
            await db.SaveChangesAsync();
        }
        await GhiDangMuonAsync(doc, ma[1], HomNay.AddDays(5), maPhieuMuon: maPhieu);

        var ketQua = await GoiAsync(s => s.LoansAsync(new LoanReportQuery { From = HomNay, To = HomNay }));

        Assert.Equal(2, ketQua.Single().SoLuot);
    }

    [Fact]
    public async Task Loans_mac_dinh_30_ngay_gan_nhat()
    {
        var ketQua = await GoiAsync(s => s.LoansAsync(new LoanReportQuery()));

        Assert.Equal(30, ketQua.Count);
        Assert.Equal("2026-10-11", ketQua[0].Ky);
        Assert.Equal("2026-11-09", ketQua[^1].Ky);
    }

    [Fact]
    public async Task Khoang_nguoc_bi_tu_choi()
        => await Assert.ThrowsAsync<BusinessRuleException>(
            () => GoiAsync(s => s.LoansAsync(new LoanReportQuery { From = HomNay, To = HomNay.AddDays(-1) })));

    [Fact]
    public async Task From_sau_hom_nay_khi_bo_trong_To_bi_tu_choi()
        => await Assert.ThrowsAsync<BusinessRuleException>(
            () => GoiAsync(s => s.LoansAsync(new LoanReportQuery { From = HomNay.AddDays(1) })));

    [Fact]
    public async Task Khoang_qua_5_nam_bi_tu_choi()
        => await Assert.ThrowsAsync<BusinessRuleException>(
            () => GoiAsync(s => s.LoansAsync(new LoanReportQuery { From = HomNay.AddYears(-6), To = HomNay })));

    // ---------------- Sách mượn nhiều ----------------

    [Fact]
    public async Task TopBooks_xep_giam_dan_gioi_han_top_va_loc_khoang()
    {
        var doc = await TaoBanDocAsync();
        var (sachA, maA) = await TaoSachAsync(ten: "Sách A");
        var (sachB, maB) = await TaoSachAsync(ten: "Sách B");
        var (_, maC) = await TaoSachAsync(ten: "Sách C");
        await GhiLuotMuonAsync(doc, maA[0], BayGio.AddDays(-1));
        await GhiLuotMuonAsync(doc, maB[0], BayGio.AddDays(-1));
        await GhiLuotMuonAsync(doc, maB[0], BayGio.AddDays(-2));
        await GhiLuotMuonAsync(doc, maC[0], BayGio.AddDays(-40)); // ngoài khoảng

        var ketQua = await GoiAsync(s => s.TopBooksAsync(new TopBooksReportQuery { Top = 5 }));

        Assert.Equal([sachB, sachA], ketQua.Select(x => x.MaDauSach));
        Assert.Equal([2, 1], ketQua.Select(x => x.SoLuotMuon));

        var top1 = await GoiAsync(s => s.TopBooksAsync(new TopBooksReportQuery { Top = 1 }));
        Assert.Equal(sachB, top1.Single().MaDauSach);
    }

    // ---------------- Quá hạn ----------------

    [Fact]
    public async Task Overdue_gom_ca_cuon_chua_danh_dau_tinh_phi_va_tre_lau_nhat_truoc()
    {
        var doc = await TaoBanDocAsync(ten: "Nguyễn Văn A");
        var (_, ma) = await TaoSachAsync(soBan: 4, giaBia: 5_000);
        await GhiDangMuonAsync(doc, ma[0], HomNay.AddDays(-1));                                   // chưa được tác vụ nền đánh dấu
        await GhiDangMuonAsync(doc, ma[1], HomNay.AddDays(-30), TrangThaiChiTietMuon.QuaHan);     // phí chạm trần giá bìa
        await GhiDangMuonAsync(doc, ma[2], HomNay);                                                // đến hạn hôm nay, chưa quá hạn
        await GhiDangMuonAsync(doc, ma[3], HomNay.AddDays(5));

        var ketQua = await GoiAsync(s => s.OverdueAsync(new PagingQuery()));

        Assert.Equal(2, ketQua.TotalItems);
        Assert.Equal([ma[1], ma[0]], ketQua.Items.Select(x => x.MaCaBiet));
        Assert.Equal(30, ketQua.Items[0].SoNgayTre);
        Assert.Equal(5_000, ketQua.Items[0].PhiTreHanDuKien);
        Assert.Equal(1, ketQua.Items[1].SoNgayTre);
        Assert.Equal(2_000, ketQua.Items[1].PhiTreHanDuKien);
        Assert.Equal("Nguyễn Văn A", ketQua.Items[0].HoTenBanDoc);
        Assert.Equal(doc.SoThe, ketQua.Items[0].SoThe);
    }

    // ---------------- Phí ----------------

    private async Task GhiPhiNgayAsync(Doc doc, LoaiPhi loai, decimal soTien, TrangThaiPhi trangThai, DateTime ngayLap)
    {
        await using var scope = Host.NewScope();
        var db = Db(scope);
        db.KhoanPhis.Add(new KhoanPhi { MaBanDoc = doc.MaBanDoc, LoaiPhi = loai, SoTien = soTien, TrangThai = trangThai, NgayLap = ngayLap });
        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Fees_tong_theo_loai_va_trang_thai_loc_theo_ngay_lap()
    {
        var doc = await TaoBanDocAsync();
        await GhiPhiNgayAsync(doc, LoaiPhi.TreHan, 2_000, TrangThaiPhi.DaThanhToan, BayGio);
        await GhiPhiNgayAsync(doc, LoaiPhi.TreHan, 4_000, TrangThaiPhi.DaThanhToan, BayGio);
        await GhiPhiNgayAsync(doc, LoaiPhi.TreHan, 6_000, TrangThaiPhi.ChuaThanhToan, BayGio);
        await GhiPhiNgayAsync(doc, LoaiPhi.MatSach, 100_000, TrangThaiPhi.Mien, BayGio);
        await GhiPhiNgayAsync(doc, LoaiPhi.HuHong, 9_000, TrangThaiPhi.DaThanhToan, BayGio.AddDays(-40)); // ngoài khoảng

        var ketQua = await GoiAsync(s => s.FeesAsync(new ReportRangeQuery()));

        Assert.Equal(
            [
                new BaoCaoPhiTheoLoaiDto(LoaiPhi.TreHan, 6_000, 6_000, 0),
                new BaoCaoPhiTheoLoaiDto(LoaiPhi.HuHong, 0, 0, 0),
                new BaoCaoPhiTheoLoaiDto(LoaiPhi.MatSach, 0, 0, 100_000),
            ],
            ketQua.TheoLoai);
        Assert.Equal(6_000, ketQua.TongDaThu);
        Assert.Equal(6_000, ketQua.TongChuaThu);
        Assert.Equal(100_000, ketQua.TongMien);
    }

    // ---------------- Dashboard ----------------

    [Fact]
    public async Task Dashboard_dem_dung_so_lieu_va_du_30_ngay()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(soBan: 4);
        var (sachXoa, _) = await TaoSachAsync(soBan: 2);
        await using (var scope = Host.NewScope())
        {
            var db = Db(scope);
            (await db.DauSachs.SingleAsync(d => d.MaDauSach == sachXoa)).DaXoa = true;
            (await db.BanSaos.SingleAsync(b => b.MaCaBiet == ma[3])).TrangThai = TrangThaiBanSao.ThanhLy;
            await db.SaveChangesAsync();
        }

        await GhiDangMuonAsync(doc, ma[0], HomNay.AddDays(-1));
        await GhiDangMuonAsync(doc, ma[1], HomNay.AddDays(5));
        await GhiLuotMuonAsync(doc, ma[2], BayGio);
        await GhiPhiAsync(doc, 3_000);
        await GhiPhiAsync(doc, 7_000);
        await GhiPhiAsync(doc, 50_000, TrangThaiPhi.DaThanhToan);

        var ketQua = await GoiAsync(s => s.DashboardAsync());

        Assert.Equal(1, ketQua.TongDauSach);
        Assert.Equal(3, ketQua.TongBanSao);
        Assert.Equal(1, ketQua.TongBanDoc);
        Assert.Equal(2, ketQua.SoPhieuDangMuon);
        Assert.Equal(1, ketQua.SoCuonQuaHan);
        Assert.Equal(10_000, ketQua.PhiChuaThu);
        Assert.Equal(30, ketQua.LuotMuon30Ngay.Count);
        Assert.Equal(new LuotMuonTheoKyDto("2026-11-09", 1), ketQua.LuotMuon30Ngay[^1]);
    }

    // ---------------- Xuất Excel ----------------

    [Fact]
    public async Task Export_loans_ghi_dung_tieu_de_va_du_lieu()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await GhiLuotMuonAsync(doc, ma[0], BayGio);

        var file = await GoiAsync(s => s.ExportAsync(new ReportExportQuery { Type = "loans", From = HomNay, To = HomNay }));

        Assert.Equal("bao-cao-loans-20261109.xlsx", file.TenFile);
        using var workbook = new XLWorkbook(new MemoryStream(file.NoiDung));
        var sheet = workbook.Worksheet(1);
        Assert.Equal("Báo cáo lượt mượn", sheet.Cell(1, 1).GetString());
        Assert.Equal("Từ 09/11/2026 đến 09/11/2026", sheet.Cell(2, 1).GetString());
        Assert.Equal("Kỳ", sheet.Cell(4, 1).GetString());
        Assert.Equal("2026-11-09", sheet.Cell(5, 1).GetString());
        Assert.Equal(1, sheet.Cell(5, 2).GetValue<int>());
    }

    [Fact]
    public async Task Export_top_books_co_so_thu_tu()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync(ten: "Lập trình C#");
        await GhiLuotMuonAsync(doc, ma[0], BayGio);

        var file = await GoiAsync(s => s.ExportAsync(new ReportExportQuery { Type = "top-books" }));

        using var workbook = new XLWorkbook(new MemoryStream(file.NoiDung));
        var sheet = workbook.Worksheet(1);
        Assert.Equal(1, sheet.Cell(5, 1).GetValue<int>());
        Assert.Equal("Lập trình C#", sheet.Cell(5, 2).GetString());
        Assert.Equal(1, sheet.Cell(5, 5).GetValue<int>());
    }

    [Fact]
    public async Task Export_overdue_ghi_ngay_dang_ngay_va_tien_dang_so()
    {
        var doc = await TaoBanDocAsync();
        var (_, ma) = await TaoSachAsync();
        await GhiDangMuonAsync(doc, ma[0], HomNay.AddDays(-3));

        var file = await GoiAsync(s => s.ExportAsync(new ReportExportQuery { Type = "overdue" }));

        using var workbook = new XLWorkbook(new MemoryStream(file.NoiDung));
        var sheet = workbook.Worksheet(1);
        Assert.Equal(ma[0], sheet.Cell(5, 1).GetString());
        Assert.Equal(HomNay.AddDays(-3).ToDateTime(TimeOnly.MinValue), sheet.Cell(5, 7).GetDateTime());
        Assert.Equal(3, sheet.Cell(5, 8).GetValue<int>());
        Assert.Equal(6_000m, sheet.Cell(5, 9).GetValue<decimal>());
    }

    [Fact]
    public async Task Export_fees_co_dong_tong_cong()
    {
        var doc = await TaoBanDocAsync();
        await GhiPhiNgayAsync(doc, LoaiPhi.TreHan, 2_000, TrangThaiPhi.DaThanhToan, BayGio);
        await GhiPhiNgayAsync(doc, LoaiPhi.MatSach, 8_000, TrangThaiPhi.DaThanhToan, BayGio);

        var file = await GoiAsync(s => s.ExportAsync(new ReportExportQuery { Type = "fees" }));

        using var workbook = new XLWorkbook(new MemoryStream(file.NoiDung));
        var sheet = workbook.Worksheet(1);
        Assert.Equal("Trễ hạn", sheet.Cell(5, 1).GetString());
        Assert.Equal("Tổng cộng", sheet.Cell(8, 1).GetString());
        Assert.Equal(10_000m, sheet.Cell(8, 2).GetValue<decimal>());
    }

    [Fact]
    public async Task Export_khong_co_du_lieu_van_tao_duoc_file()
    {
        var file = await GoiAsync(s => s.ExportAsync(new ReportExportQuery { Type = "overdue" }));

        using var workbook = new XLWorkbook(new MemoryStream(file.NoiDung));
        Assert.Equal("Mã cá biệt", workbook.Worksheet(1).Cell(4, 1).GetString());
    }

    // ---------------- Validator ----------------

    [Theory]
    [InlineData("loans", true)]
    [InlineData("top-books", true)]
    [InlineData("overdue", true)]
    [InlineData("fees", true)]
    [InlineData("khac", false)]
    [InlineData(null, false)]
    public void Validator_export_kiem_tra_type(string? type, bool hopLe)
        => Assert.Equal(hopLe, new ReportExportQueryValidator().Validate(new ReportExportQuery { Type = type }).IsValid);

    [Theory]
    [InlineData(null, true)]
    [InlineData("day", true)]
    [InlineData("month", true)]
    [InlineData("year", false)]
    public void Validator_loans_kiem_tra_groupBy(string? groupBy, bool hopLe)
        => Assert.Equal(hopLe, new LoanReportQueryValidator().Validate(new LoanReportQuery { GroupBy = groupBy }).IsValid);

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Validator_top_gioi_han(int top, bool hopLe)
        => Assert.Equal(hopLe, new TopBooksReportQueryValidator().Validate(new TopBooksReportQuery { Top = top }).IsValid);
}

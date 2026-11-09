using System.Globalization;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.BorrowRequests;
using Library.Application.Features.Notifications;
using Library.Application.Features.Reservations;
using Library.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.BackgroundJobs;

/// <summary>
/// Tác vụ hằng ngày: chạy bù khi khởi động nếu hôm nay chưa chạy, sau đó chạy lúc 00:05 giờ Việt Nam.
/// Khóa <c>CauHinh["NgayChayTacVuNen"]</c> bảo đảm mỗi ngày chỉ chạy một lần.
/// </summary>
public class DailyJobService(IServiceScopeFactory scopeFactory, IClock clock, ILogger<DailyJobService> logger) : BackgroundService
{
    private const string DinhDangNgay = "yyyy-MM-dd";
    private const int SoNgayNhacTruocHan = 2;
    private static readonly TimeSpan GioChay = TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await ChayKhongNemLoiAsync(stoppingToken);
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(ThoiGianDenLanChayTiepTheo(clock.UtcNow), stoppingToken);
                await ChayKhongNemLoiAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Ứng dụng đang dừng.
        }
    }

    /// <summary>Khoảng chờ đến 00:05 giờ Việt Nam kế tiếp.</summary>
    public static TimeSpan ThoiGianDenLanChayTiepTheo(DateTime utcNow)
    {
        var moc = VnTime.DauNgayUtc(VnTime.NgayVn(utcNow)) + GioChay;
        if (moc <= utcNow) moc = moc.AddDays(1);
        return moc - utcNow;
    }

    /// <summary>Chạy tác vụ một lần; đã chạy hôm nay thì bỏ qua.</summary>
    /// <returns>true nếu thực sự chạy, false nếu bỏ qua.</returns>
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var homNay = clock.Today;
        var giaTriHomNay = homNay.ToString(DinhDangNgay, CultureInfo.InvariantCulture);

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var daChay = await scope.ServiceProvider.GetRequiredService<ICauHinhService>()
                .LayGiaTriAsync(CauHinhKeys.NgayChayTacVuNen, cancellationToken);
            if (daChay == giaTriHomNay) return false;
        }

        // Mỗi bước một scope: bước lỗi để lại entity dở trong DbContext sẽ không làm hỏng các bước sau.
        await ChayBuocAsync("Đánh dấu quá hạn", sp => DanhDauQuaHanAsync(sp, homNay, cancellationToken), cancellationToken);
        await ChayBuocAsync("Nhắc sắp đến hạn", sp => NhacSapDenHanAsync(sp, homNay, cancellationToken), cancellationToken);
        await ChayBuocAsync("Hủy yêu cầu mượn quá hạn nhận",
            sp => sp.GetRequiredService<IBorrowRequestService>().XuLyQuaHanNhanAsync(cancellationToken), cancellationToken);
        await ChayBuocAsync("Hết hạn giữ đặt trước",
            sp => sp.GetRequiredService<IReservationService>().XuLyHetHanGiuAsync(cancellationToken), cancellationToken);
        await ChayBuocAsync("Ghi ngày chạy", async sp =>
        {
            await sp.GetRequiredService<ICauHinhService>().DatGiaTriAsync(CauHinhKeys.NgayChayTacVuNen, giaTriHomNay, cancellationToken);
            return 1;
        }, cancellationToken);

        return true;
    }

    private async Task ChayKhongNemLoiAsync(CancellationToken stoppingToken)
    {
        try
        {
            await RunOnceAsync(stoppingToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Tác vụ nền hằng ngày thất bại.");
        }
    }

    private async Task ChayBuocAsync(string ten, Func<IServiceProvider, Task<int>> buoc, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var soBanGhi = await buoc(scope.ServiceProvider);
            logger.LogInformation("Tác vụ nền – {Buoc}: {SoBanGhi} bản ghi.", ten, soBanGhi);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Tác vụ nền – {Buoc} thất bại.", ten);
        }
    }

    private static async Task<int> DanhDauQuaHanAsync(IServiceProvider sp, DateOnly homNay, CancellationToken cancellationToken)
    {
        var db = sp.GetRequiredService<IAppDbContext>();
        var notifications = sp.GetRequiredService<INotificationService>();

        var quaHan = await db.ChiTietPhieuMuons
            .Include(c => c.BanSao).ThenInclude(b => b.DauSach)
            .Include(c => c.PhieuMuon).ThenInclude(p => p.TheThuVien).ThenInclude(t => t.BanDoc)
            .Where(c => c.TrangThai == TrangThaiChiTietMuon.DangMuon && c.HanTra < homNay)
            .ToListAsync(cancellationToken);

        foreach (var chiTiet in quaHan)
        {
            chiTiet.TrangThai = TrangThaiChiTietMuon.QuaHan;
            notifications.Them(
                chiTiet.PhieuMuon.TheThuVien.BanDoc.MaNguoiDung,
                "Sách đã quá hạn",
                $"Sách \"{chiTiet.BanSao.DauSach.TenSach}\" đã quá hạn trả từ ngày {chiTiet.HanTra:dd/MM/yyyy}. "
                + "Vui lòng trả sách sớm để tránh phát sinh thêm phí.");
        }

        await db.SaveChangesAsync(cancellationToken);
        return quaHan.Count;
    }

    private static async Task<int> NhacSapDenHanAsync(IServiceProvider sp, DateOnly homNay, CancellationToken cancellationToken)
    {
        var db = sp.GetRequiredService<IAppDbContext>();
        var notifications = sp.GetRequiredService<INotificationService>();
        var ngayCanNhac = homNay.AddDays(SoNgayNhacTruocHan);

        var sapDenHan = await db.ChiTietPhieuMuons.AsNoTracking()
            .Where(c => c.TrangThai == TrangThaiChiTietMuon.DangMuon && c.HanTra == ngayCanNhac)
            .Select(c => new { c.PhieuMuon.TheThuVien.BanDoc.MaNguoiDung, c.BanSao.DauSach.TenSach, c.HanTra })
            .ToListAsync(cancellationToken);

        foreach (var cuon in sapDenHan)
        {
            notifications.Them(
                cuon.MaNguoiDung,
                "Sách sắp đến hạn trả",
                $"Sách \"{cuon.TenSach}\" sẽ đến hạn trả vào ngày {cuon.HanTra:dd/MM/yyyy}.");
        }

        await db.SaveChangesAsync(cancellationToken);
        return sapDenHan.Count;
    }
}

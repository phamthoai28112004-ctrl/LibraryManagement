using System.Globalization;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Persistence.Seed;

/// <summary>
/// Dữ liệu mẫu cho Development (SPEC mục 8). Idempotent: chỉ thêm phần còn thiếu.
/// Đã có vai trò, tài khoản admin/thuthu, tham số CauHinh (Phase 2), danh mục + đầu sách + bản sao (Phase 3),
/// bạn đọc + thẻ (Phase 4), phiếu mượn + phí (Phase 5), đặt trước + yêu cầu mượn + thông báo (Phase 6).
/// </summary>
public class DataSeeder(
    AppDbContext db,
    UserManager<NguoiDung> userManager,
    RoleManager<VaiTro> roleManager,
    IClock clock,
    CatalogSeeder catalogSeeder,
    ReaderSeeder readerSeeder,
    LoanSeeder loanSeeder,
    ReservationSeeder reservationSeeder,
    ILogger<DataSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedNenAsync(cancellationToken);
        await catalogSeeder.SeedAsync(cancellationToken);
        await readerSeeder.SeedAsync(cancellationToken);
        await loanSeeder.SeedAsync(cancellationToken);
        await reservationSeeder.SeedAsync(cancellationToken);
    }

    /// <summary>Phần nền: vai trò, tài khoản admin/thuthu và tham số CauHinh (không gồm danh mục, bạn đọc).</summary>
    public async Task SeedNenAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        await SeedUserAsync("admin", "admin@library.local", "Quản trị viên", "Admin@123", Roles.Admin);
        await SeedUserAsync("thuthu", "thuthu@library.local", "Thủ thư", "ThuThu@123", Roles.ThuThu);
        await SeedCauHinhAsync(cancellationToken);
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in Roles.All)
        {
            if (await roleManager.RoleExistsAsync(role)) continue;
            var result = await roleManager.CreateAsync(new VaiTro(role));
            if (!result.Succeeded) throw new InvalidOperationException($"Không tạo được vai trò {role}: {Mo(result)}");
        }
    }

    private async Task SeedUserAsync(string tenDangNhap, string email, string hoTen, string matKhau, string role)
    {
        if (await userManager.FindByNameAsync(tenDangNhap) is not null) return;

        var user = new NguoiDung { UserName = tenDangNhap, Email = email, EmailConfirmed = true, HoTen = hoTen, HoatDong = true, NgayTao = clock.UtcNow };
        var created = await userManager.CreateAsync(user, matKhau);
        if (!created.Succeeded) throw new InvalidOperationException($"Không tạo được tài khoản {tenDangNhap}: {Mo(created)}");

        var added = await userManager.AddToRoleAsync(user, role);
        if (!added.Succeeded) throw new InvalidOperationException($"Không gán vai trò cho {tenDangNhap}: {Mo(added)}");

        logger.LogInformation("Seed: đã tạo tài khoản {TenDangNhap} ({Role}).", tenDangNhap, role);
    }

    private async Task SeedCauHinhAsync(CancellationToken cancellationToken)
    {
        if (await db.CauHinhs.AnyAsync(cancellationToken)) return;

        var d = new QuyDinh();
        db.CauHinhs.AddRange(
            Dong(CauHinhKeys.SoThangHieuLucThe, d.SoThangHieuLucThe, "QD01 – Số tháng hiệu lực của thẻ"),
            Dong(CauHinhKeys.SoCuonToiDa, d.SoCuonToiDa, "QD02 – Số cuốn mượn đồng thời tối đa"),
            Dong(CauHinhKeys.SoNgayMuon, d.SoNgayMuon, "QD03 – Số ngày mượn"),
            Dong(CauHinhKeys.SoLanGiaHanToiDa, d.SoLanGiaHanToiDa, "QD04 – Số lần gia hạn tối đa"),
            Dong(CauHinhKeys.SoNgayGiaHan, d.SoNgayGiaHan, "QD04 – Số ngày mỗi lần gia hạn"),
            Dong(CauHinhKeys.PhiTreHanMoiNgay, d.PhiTreHanMoiNgay, "QD05 – Phí trễ hạn mỗi ngày (đồng)"),
            Dong(CauHinhKeys.SoDatTruocToiDa, d.SoDatTruocToiDa, "QD09 – Số đặt trước hoạt động tối đa"),
            Dong(CauHinhKeys.SoNgayGiuDatTruoc, d.SoNgayGiuDatTruoc, "QD09 – Số ngày giữ sách đặt trước"),
            Dong(CauHinhKeys.SoNgayNhanYeuCauMuon, d.SoNgayNhanYeuCauMuon, "QD10 – Số ngày nhận sách theo yêu cầu mượn"));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static CauHinh Dong(string khoa, decimal giaTri, string moTa)
        => new() { MaKhoa = khoa, GiaTri = giaTri.ToString("0", CultureInfo.InvariantCulture), MoTa = moTa };

    private static string Mo(IdentityResult result) => string.Join("; ", result.Errors.Select(e => e.Description));
}

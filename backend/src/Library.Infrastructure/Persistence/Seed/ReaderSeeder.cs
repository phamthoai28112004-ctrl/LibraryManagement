using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Admin;
using Library.Application.Features.Readers;
using Library.Domain.Entities;
using Library.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Persistence.Seed;

/// <summary>
/// Seed bạn đọc + thẻ (SPEC mục 8): <c>bandoc1..bandoc6</c> (có tài khoản, mật khẩu BanDoc@123) và 30 bạn đọc không tài khoản.
/// Idempotent: tài khoản đã có thì bỏ qua; 30 bạn đọc chỉ seed khi chưa có bạn đọc nào không tài khoản.
/// </summary>
/// <remarks>
/// <c>bandoc4</c> "có 1 cuốn quá hạn" cần phiếu mượn nên do <see cref="LoanSeeder"/> bổ sung; ở đây bandoc4 chỉ có thẻ hợp lệ.
/// </remarks>
public class ReaderSeeder(
    AppDbContext db,
    UserManager<NguoiDung> userManager,
    ICauHinhService cauHinh,
    IClock clock,
    ILogger<ReaderSeeder> logger)
{
    private const string MatKhauMau = "BanDoc@123";

    private static readonly string[] Ho = ["Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Vũ", "Võ", "Đặng"];
    private static readonly string[] DemNam = ["Văn", "Minh", "Quốc", "Đức", "Hữu", "Thanh"];
    private static readonly string[] DemNu = ["Thị", "Ngọc", "Thu", "Khánh", "Mai", "Bảo"];
    private static readonly string[] TenNam = ["An", "Bình", "Cường", "Dũng", "Hải", "Khoa", "Long", "Nam", "Phúc", "Sơn"];
    private static readonly string[] TenNu = ["Anh", "Chi", "Dung", "Giang", "Hà", "Lan", "Linh", "Ngân", "Trang", "Vy"];
    private static readonly string[] DiaChi =
    [
        "Quận 1, TP. Hồ Chí Minh", "Quận Bình Thạnh, TP. Hồ Chí Minh", "TP. Thủ Đức, TP. Hồ Chí Minh",
        "Quận Cầu Giấy, Hà Nội", "Quận Hải Châu, Đà Nẵng", "TP. Biên Hòa, Đồng Nai",
    ];

    private record TaiKhoanMau(string TenDangNhap, string HoTen, LoaiBanDoc Loai, GioiTinh GioiTinh, int NamSinh);

    private static readonly TaiKhoanMau[] TaiKhoan =
    [
        new("bandoc1", "Nguyễn Văn An", LoaiBanDoc.SinhVien, GioiTinh.Nam, 2003),
        new("bandoc2", "Trần Thị Bích", LoaiBanDoc.SinhVien, GioiTinh.Nu, 2002),
        new("bandoc3", "Lê Minh Châu", LoaiBanDoc.GiangVien, GioiTinh.Nu, 1984),
        new("bandoc4", "Phạm Quốc Dũng", LoaiBanDoc.SinhVien, GioiTinh.Nam, 2001),
        new("bandoc5", "Hoàng Thu Hà", LoaiBanDoc.SinhVien, GioiTinh.Nu, 2000),
        new("bandoc6", "Vũ Đức Khải", LoaiBanDoc.Khac, GioiTinh.Nam, 1995),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var quyDinh = await cauHinh.LayQuyDinhAsync(cancellationToken);
        var homNay = clock.Today;
        var soThe = new SoTheCounter(homNay.Year, await SoLonNhatAsync(homNay.Year, cancellationToken));

        await SeedTaiKhoanAsync(quyDinh.SoThangHieuLucThe, homNay, soThe, cancellationToken);
        await SeedDocGiaKhongTaiKhoanAsync(quyDinh.SoThangHieuLucThe, homNay, soThe, cancellationToken);
    }

    private async Task SeedTaiKhoanAsync(int soThang, DateOnly homNay, SoTheCounter soThe, CancellationToken cancellationToken)
    {
        for (var i = 0; i < TaiKhoan.Length; i++)
        {
            var mau = TaiKhoan[i];
            if (await userManager.FindByNameAsync(mau.TenDangNhap) is not null) continue;

            var email = $"{mau.TenDangNhap}@library.local";
            var user = new NguoiDung
            {
                UserName = mau.TenDangNhap, Email = email, EmailConfirmed = true,
                HoTen = mau.HoTen, HoatDong = true, NgayTao = clock.UtcNow,
            };
            var created = await userManager.CreateAsync(user, MatKhauMau);
            if (!created.Succeeded) throw new InvalidOperationException($"Không tạo được {mau.TenDangNhap}: {Mo(created)}");
            var role = await userManager.AddToRoleAsync(user, Roles.BanDoc);
            if (!role.Succeeded) throw new InvalidOperationException($"Không gán vai trò cho {mau.TenDangNhap}: {Mo(role)}");

            var banDoc = new BanDoc
            {
                MaNguoiDung = user.Id,
                HoTen = mau.HoTen,
                NgaySinh = new DateOnly(mau.NamSinh, 3 + i, 10 + i),
                GioiTinh = mau.GioiTinh,
                LoaiBanDoc = mau.Loai,
                SoGiayTo = $"07990{i + 1:D5}",
                Email = email,
                SoDienThoai = $"0912{345600 + i:D6}",
                DiaChi = DiaChi[i % DiaChi.Length],
                NgayTao = clock.UtcNow,
            };

            // bandoc5: thẻ đã hết hạn; bandoc6: thẻ đang bị khóa; còn lại: thẻ hợp lệ.
            var the = mau.TenDangNhap switch
            {
                "bandoc5" => TheMau(banDoc, soThe, homNay.AddMonths(-soThang - 2), homNay.AddDays(-45), TrangThaiThe.HoatDong, null),
                "bandoc6" => TheMau(banDoc, soThe, homNay.AddMonths(-3), homNay.AddMonths(soThang - 3), TrangThaiThe.BiKhoa, "Chưa bồi thường sách làm mất (dữ liệu mẫu)"),
                _ => TheMau(banDoc, soThe, homNay.AddDays(-30 * (i + 1)), homNay.AddDays(-30 * (i + 1)).AddMonths(soThang), TrangThaiThe.HoatDong, null),
            };
            db.TheThuViens.Add(the);
            logger.LogInformation("Seed: đã tạo bạn đọc {TenDangNhap} (thẻ {SoThe}).", mau.TenDangNhap, the.SoThe);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedDocGiaKhongTaiKhoanAsync(int soThang, DateOnly homNay, SoTheCounter soThe, CancellationToken cancellationToken)
    {
        if (await db.BanDocs.AnyAsync(x => x.MaNguoiDung == null, cancellationToken)) return;

        var daDung = TaiKhoan.Select(t => t.HoTen).ToHashSet();
        for (var i = 0; i < 30; i++)
        {
            var nu = i % 2 == 1;
            var ten = nu ? TenNu[(i / 2) % TenNu.Length] : TenNam[(i / 2) % TenNam.Length];
            var dems = nu ? DemNu : DemNam;
            // Họ tên ghép theo công thức nên có thể trùng; đổi tên đệm cho đến khi duy nhất để dữ liệu mẫu dễ phân biệt.
            string hoTen;
            for (var k = 0; daDung.Contains(hoTen = $"{Ho[(i + k / dems.Length) % Ho.Length]} {dems[(i + k) % dems.Length]} {ten}"); k++) { }
            daDung.Add(hoTen);
            var loai = i % 6 == 5 ? LoaiBanDoc.GiangVien : i % 6 == 4 ? LoaiBanDoc.Khac : LoaiBanDoc.SinhVien;
            var namSinh = loai == LoaiBanDoc.GiangVien ? 1975 + i % 15 : loai == LoaiBanDoc.Khac ? 1985 + i % 12 : 2000 + i % 6;

            var banDoc = new BanDoc
            {
                HoTen = hoTen,
                NgaySinh = new DateOnly(namSinh, 1 + i % 12, 1 + i % 28),
                GioiTinh = nu ? GioiTinh.Nu : GioiTinh.Nam,
                LoaiBanDoc = loai,
                SoGiayTo = $"07900{i + 1:D5}",
                Email = $"docgia{i + 1:D2}@example.com",
                SoDienThoai = $"0987{100000 + i * 137:D6}",
                DiaChi = DiaChi[i % DiaChi.Length],
                NgayTao = clock.UtcNow.AddDays(-(60 - i)),
            };
            var ngayCap = homNay.AddDays(-(10 + i * 9));
            db.TheThuViens.Add(TheMau(banDoc, soThe, ngayCap, ngayCap.AddMonths(soThang), TrangThaiThe.HoatDong, null));
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seed: đã thêm 30 bạn đọc không tài khoản.");
    }

    private static TheThuVien TheMau(BanDoc banDoc, SoTheCounter soThe, DateOnly ngayCap, DateOnly ngayHetHan, TrangThaiThe trangThai, string? lyDoKhoa)
        => new() { BanDoc = banDoc, SoThe = soThe.Tiep(), NgayCap = ngayCap, NgayHetHan = ngayHetHan, TrangThai = trangThai, LyDoKhoa = lyDoKhoa };

    private async Task<int> SoLonNhatAsync(int nam, CancellationToken cancellationToken)
    {
        var prefix = ReaderCodes.PrefixNam(nam);
        var lonNhat = await db.TheThuViens
            .Where(t => t.SoThe.StartsWith(prefix) && t.SoThe.Length == ReaderCodes.Length)
            .OrderByDescending(t => t.SoThe).Select(t => t.SoThe).FirstOrDefaultAsync(cancellationToken);
        return ReaderCodes.SoLonNhat(lonNhat, nam);
    }

    private sealed class SoTheCounter(int nam, int batDau)
    {
        private int _so = batDau;
        public string Tiep() => ReaderCodes.Format(nam, ++_so);
    }

    private static string Mo(IdentityResult result) => string.Join("; ", result.Errors.Select(e => e.Description));
}

using Microsoft.AspNetCore.Identity;

namespace Library.Domain.Entities;

/// <summary>Tài khoản đăng nhập. Giữ tên thuộc tính Identity gốc (Id, UserName, Email, PasswordHash, PhoneNumber, AccessFailedCount, LockoutEnd).</summary>
public class NguoiDung : IdentityUser<int>
{
    public string HoTen { get; set; } = null!;
    public string? AnhDaiDien { get; set; }
    public bool HoatDong { get; set; } = true;
    public DateTime NgayTao { get; set; }
}

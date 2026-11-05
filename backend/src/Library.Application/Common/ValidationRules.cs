using FluentValidation;
using Library.Application.Abstractions;

namespace Library.Application.Common;

/// <summary>Quy tắc dùng chung cho validator; khớp password policy trong Identity (≥ 8, hoa, thường, số).</summary>
public static class ValidationRules
{
    public static IRuleBuilderOptions<T, string> MatKhauHopLe<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Mật khẩu không được để trống.")
            .MinimumLength(8).WithMessage("Mật khẩu phải có ít nhất 8 ký tự.")
            .MaximumLength(100).WithMessage("Mật khẩu tối đa 100 ký tự.")
            .Matches("[A-Z]").WithMessage("Mật khẩu phải có ít nhất một chữ hoa.")
            .Matches("[a-z]").WithMessage("Mật khẩu phải có ít nhất một chữ thường.")
            .Matches("[0-9]").WithMessage("Mật khẩu phải có ít nhất một chữ số.");

    public static IRuleBuilderOptions<T, string> TenDangNhapHopLe<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Tên đăng nhập không được để trống.")
            .Length(3, 50).WithMessage("Tên đăng nhập từ 3 đến 50 ký tự.")
            .Matches("^[A-Za-z0-9._-]+$").WithMessage("Tên đăng nhập chỉ gồm chữ không dấu, số, dấu chấm, gạch dưới, gạch ngang.");

    public static IRuleBuilderOptions<T, string> EmailHopLe<T>(this IRuleBuilder<T, string> rule)
        => rule
            .NotEmpty().WithMessage("Email không được để trống.")
            .MaximumLength(100).WithMessage("Email tối đa 100 ký tự.")
            .EmailAddress().WithMessage("Email không đúng định dạng.");

    public static IRuleBuilderOptions<T, string?> SoDienThoaiHopLe<T>(this IRuleBuilder<T, string?> rule)
        => rule
            .Must(s => string.IsNullOrEmpty(s) || PhoneRegex.IsMatch(s))
            .WithMessage("Số điện thoại không hợp lệ.");

    public static IRuleBuilderOptions<T, DateOnly?> NgaySinhHopLe<T>(this IRuleBuilder<T, DateOnly?> rule, IClock clock)
        => rule
            .Must(d => d is null || (d.Value.Year >= 1900 && d.Value <= clock.Today))
            .WithMessage("Ngày sinh không hợp lệ.");

    private static readonly System.Text.RegularExpressions.Regex PhoneRegex = new(@"^\+?\d{8,14}$");
}

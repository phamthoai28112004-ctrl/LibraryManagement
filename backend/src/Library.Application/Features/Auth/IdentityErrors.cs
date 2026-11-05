using Microsoft.AspNetCore.Identity;

namespace Library.Application.Features.Auth;

/// <summary>Chuyển IdentityError (tiếng Anh) thành thông báo tiếng Việt.</summary>
public static class IdentityErrors
{
    public static IReadOnlyList<string> ToMessages(IEnumerable<IdentityError> errors)
        => errors.Select(Translate).Distinct().ToList();

    private static string Translate(IdentityError e) => e.Code switch
    {
        nameof(IdentityErrorDescriber.DuplicateUserName) => "Tên đăng nhập đã được sử dụng.",
        nameof(IdentityErrorDescriber.DuplicateEmail) => "Email đã được sử dụng.",
        nameof(IdentityErrorDescriber.InvalidUserName) => "Tên đăng nhập không hợp lệ.",
        nameof(IdentityErrorDescriber.InvalidEmail) => "Email không hợp lệ.",
        nameof(IdentityErrorDescriber.PasswordTooShort) => "Mật khẩu phải có ít nhất 8 ký tự.",
        nameof(IdentityErrorDescriber.PasswordRequiresUpper) => "Mật khẩu phải có ít nhất một chữ hoa.",
        nameof(IdentityErrorDescriber.PasswordRequiresLower) => "Mật khẩu phải có ít nhất một chữ thường.",
        nameof(IdentityErrorDescriber.PasswordRequiresDigit) => "Mật khẩu phải có ít nhất một chữ số.",
        nameof(IdentityErrorDescriber.PasswordMismatch) => "Mật khẩu hiện tại không đúng.",
        nameof(IdentityErrorDescriber.InvalidToken) => "Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.",
        _ => "Không thể xử lý yêu cầu. Vui lòng thử lại.",
    };
}

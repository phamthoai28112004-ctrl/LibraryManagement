using FluentValidation;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Auth.Dtos;

namespace Library.Application.Features.Auth.Validators;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.TenDangNhap).NotEmpty().WithMessage("Vui lòng nhập tên đăng nhập.").MaximumLength(100);
        RuleFor(x => x.MatKhau).NotEmpty().WithMessage("Vui lòng nhập mật khẩu.").MaximumLength(100);
    }
}

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator(IClock clock)
    {
        RuleFor(x => x.TenDangNhap).TenDangNhapHopLe();
        RuleFor(x => x.Email).EmailHopLe();
        RuleFor(x => x.MatKhau).MatKhauHopLe();
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.").MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự.");
        RuleFor(x => x.SoGiayTo).NotEmpty().WithMessage("Số giấy tờ không được để trống.")
            .Matches("^[A-Za-z0-9]{6,20}$").WithMessage("Số giấy tờ gồm 6–20 chữ và số, không có khoảng trắng.");
        RuleFor(x => x.LoaiBanDoc).IsInEnum().WithMessage("Loại bạn đọc không hợp lệ.");
        RuleFor(x => x.SoDienThoai).SoDienThoaiHopLe();
        RuleFor(x => x.NgaySinh).NgaySinhHopLe(clock);
    }
}

public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email).EmailHopLe();
    }
}

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Email).EmailHopLe();
        RuleFor(x => x.Token).NotEmpty().WithMessage("Liên kết đặt lại mật khẩu không hợp lệ.");
        RuleFor(x => x.MatKhauMoi).MatKhauHopLe();
    }
}

public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.MatKhauCu).NotEmpty().WithMessage("Vui lòng nhập mật khẩu hiện tại.");
        RuleFor(x => x.MatKhauMoi).MatKhauHopLe();
        RuleFor(x => x.MatKhauMoi).NotEqual(x => x.MatKhauCu).WithMessage("Mật khẩu mới phải khác mật khẩu hiện tại.");
    }
}

public class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator(IClock clock)
    {
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.").MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự.");
        RuleFor(x => x.SoDienThoai).SoDienThoaiHopLe();
        RuleFor(x => x.GioiTinh).IsInEnum().When(x => x.GioiTinh.HasValue).WithMessage("Giới tính không hợp lệ.");
        RuleFor(x => x.DiaChi).MaximumLength(300).WithMessage("Địa chỉ tối đa 300 ký tự.");
        RuleFor(x => x.NgaySinh).NgaySinhHopLe(clock);
    }
}

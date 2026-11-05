using FluentValidation;
using Library.Application.Common;
using Library.Application.Features.Admin.Dtos;

namespace Library.Application.Features.Admin.Validators;

public class UserListQueryValidator : AbstractValidator<UserListQuery>
{
    public UserListQueryValidator()
    {
        RuleFor(x => x.Keyword).MaximumLength(100).WithMessage("Từ khóa tối đa 100 ký tự.");
        RuleFor(x => x.Role).Must(r => string.IsNullOrEmpty(r) || Roles.All.Contains(r))
            .WithMessage("Vai trò không hợp lệ.");
    }
}

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.TenDangNhap).TenDangNhapHopLe();
        RuleFor(x => x.Email).EmailHopLe();
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.").MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự.");
        RuleFor(x => x.MatKhau).MatKhauHopLe();
    }
}

public class UpdateRolesRequestValidator : AbstractValidator<UpdateRolesRequest>
{
    public UpdateRolesRequestValidator()
    {
        RuleFor(x => x.Roles).NotEmpty().WithMessage("Phải chọn ít nhất một vai trò.");
        RuleForEach(x => x.Roles).Must(r => Roles.All.Contains(r)).WithMessage("Vai trò không hợp lệ.");
    }
}

public class ResetUserPasswordRequestValidator : AbstractValidator<ResetUserPasswordRequest>
{
    public ResetUserPasswordRequestValidator()
    {
        RuleFor(x => x.MatKhauMoi).MatKhauHopLe();
    }
}

public class CapNhatQuyDinhRequestValidator : AbstractValidator<CapNhatQuyDinhRequest>
{
    public CapNhatQuyDinhRequestValidator()
    {
        RuleFor(x => x.SoThangHieuLucThe).SoDuong("Số tháng hiệu lực thẻ");
        RuleFor(x => x.SoCuonToiDa).SoDuong("Số cuốn mượn tối đa");
        RuleFor(x => x.SoNgayMuon).SoDuong("Số ngày mượn");
        RuleFor(x => x.SoLanGiaHanToiDa).SoDuong("Số lần gia hạn tối đa");
        RuleFor(x => x.SoNgayGiaHan).SoDuong("Số ngày mỗi lần gia hạn");
        RuleFor(x => x.SoDatTruocToiDa).SoDuong("Số đặt trước tối đa");
        RuleFor(x => x.SoNgayGiuDatTruoc).SoDuong("Số ngày giữ sách đặt trước");
        RuleFor(x => x.SoNgayNhanYeuCauMuon).SoDuong("Số ngày nhận yêu cầu mượn");

        RuleFor(x => x.PhiTreHanMoiNgay)
            .NotNull().WithMessage("Phí trễ hạn mỗi ngày là bắt buộc.")
            .GreaterThan(0).WithMessage("Phí trễ hạn mỗi ngày phải lớn hơn 0.")
            .LessThanOrEqualTo(10_000_000).WithMessage("Phí trễ hạn mỗi ngày quá lớn.");
    }
}

internal static class AdminRules
{
    public static IRuleBuilderOptions<T, int?> SoDuong<T>(this IRuleBuilder<T, int?> rule, string ten)
        => rule
            .NotNull().WithMessage($"{ten} là bắt buộc.")
            .GreaterThan(0).WithMessage($"{ten} phải lớn hơn 0.")
            .LessThanOrEqualTo(3650).WithMessage($"{ten} không được vượt quá 3650.");
}

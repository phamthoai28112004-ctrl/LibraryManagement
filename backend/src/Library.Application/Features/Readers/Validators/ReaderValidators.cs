using FluentValidation;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Readers.Dtos;

namespace Library.Application.Features.Readers.Validators;

public class ReaderListQueryValidator : AbstractValidator<ReaderListQuery>
{
    public ReaderListQueryValidator()
    {
        RuleFor(x => x.Keyword).MaximumLength(150).WithMessage("Từ khóa tối đa 150 ký tự.");
        RuleFor(x => x.LoaiBanDoc).IsInEnum().When(x => x.LoaiBanDoc.HasValue).WithMessage("Loại bạn đọc không hợp lệ.");
    }
}

public class LuuBanDocRequestValidator : AbstractValidator<LuuBanDocRequest>
{
    public LuuBanDocRequestValidator(IClock clock)
    {
        RuleFor(x => x.HoTen).NotEmpty().WithMessage("Họ tên không được để trống.")
            .MaximumLength(150).WithMessage("Họ tên tối đa 150 ký tự.");
        RuleFor(x => x.NgaySinh).NgaySinhHopLe(clock);
        RuleFor(x => x.GioiTinh).IsInEnum().When(x => x.GioiTinh.HasValue).WithMessage("Giới tính không hợp lệ.");
        RuleFor(x => x.LoaiBanDoc).IsInEnum().WithMessage("Loại bạn đọc không hợp lệ.");
        RuleFor(x => x.SoGiayTo).NotEmpty().WithMessage("Số giấy tờ không được để trống.")
            .MaximumLength(20).WithMessage("Số giấy tờ tối đa 20 ký tự.")
            .Matches("^[A-Za-z0-9]*$").WithMessage("Số giấy tờ chỉ gồm chữ không dấu và chữ số.");
        RuleFor(x => x.Email).MaximumLength(100).WithMessage("Email tối đa 100 ký tự.")
            .EmailAddress().When(x => !string.IsNullOrEmpty(x.Email)).WithMessage("Email không đúng định dạng.");
        RuleFor(x => x.SoDienThoai).SoDienThoaiHopLe();
        RuleFor(x => x.DiaChi).MaximumLength(300).WithMessage("Địa chỉ tối đa 300 ký tự.");
    }
}

public class KhoaTheRequestValidator : AbstractValidator<KhoaTheRequest>
{
    public KhoaTheRequestValidator()
    {
        RuleFor(x => x.LyDo).NotEmpty().WithMessage("Phải nhập lý do khóa thẻ.")
            .MaximumLength(300).WithMessage("Lý do tối đa 300 ký tự.");
    }
}

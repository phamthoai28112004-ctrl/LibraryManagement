using FluentValidation;
using Library.Application.Features.Fees.Dtos;

namespace Library.Application.Features.Fees.Validators;

public class FeeListQueryValidator : AbstractValidator<FeeListQuery>
{
    public FeeListQueryValidator()
    {
        RuleFor(x => x.TrangThai).IsInEnum().When(x => x.TrangThai.HasValue).WithMessage("Trạng thái phí không hợp lệ.");
        RuleFor(x => x.LoaiPhi).IsInEnum().When(x => x.LoaiPhi.HasValue).WithMessage("Loại phí không hợp lệ.");
    }
}

public class MienPhiRequestValidator : AbstractValidator<MienPhiRequest>
{
    public MienPhiRequestValidator()
    {
        // GhiChu của khoản phí tối đa 300 ký tự, đã gồm tiền tố "Miễn phí: ".
        RuleFor(x => x.LyDo).NotEmpty().WithMessage("Phải nhập lý do miễn phí.")
            .MaximumLength(280).WithMessage("Lý do tối đa 280 ký tự.");
    }
}

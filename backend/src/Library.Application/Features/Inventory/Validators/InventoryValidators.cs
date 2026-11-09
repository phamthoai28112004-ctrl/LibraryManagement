using FluentValidation;
using Library.Application.Features.Inventory.Dtos;
using Library.Domain.Enums;

namespace Library.Application.Features.Inventory.Validators;

public class TaoDotKiemKeRequestValidator : AbstractValidator<TaoDotKiemKeRequest>
{
    public TaoDotKiemKeRequestValidator()
    {
        RuleFor(x => x.TenDot).NotEmpty().WithMessage("Tên đợt kiểm kê không được để trống.")
            .MaximumLength(150).WithMessage("Tên đợt kiểm kê tối đa 150 ký tự.");
        RuleFor(x => x.PhamVi).MaximumLength(200).WithMessage("Phạm vi tối đa 200 ký tự.");
    }
}

public class QuetKiemKeRequestValidator : AbstractValidator<QuetKiemKeRequest>
{
    public QuetKiemKeRequestValidator()
    {
        RuleFor(x => x.MaCaBiet).NotEmpty().WithMessage("Mã cá biệt không được để trống.")
            .MaximumLength(30).WithMessage("Mã cá biệt tối đa 30 ký tự.");
        RuleFor(x => x.KetQua).Must(k => k is null or KetQuaKiemKe.CoMat or KetQuaKiemKe.HuHong)
            .WithMessage("Kết quả quét chỉ nhận Có mặt hoặc Hư hỏng.");
        RuleFor(x => x.GhiChu).MaximumLength(300).WithMessage("Ghi chú tối đa 300 ký tự.");
    }
}

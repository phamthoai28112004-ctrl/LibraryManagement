using FluentValidation;
using Library.Application.Features.Loans.Dtos;
using Library.Domain.Enums;

namespace Library.Application.Features.Loans.Validators;

public class LoanListQueryValidator : AbstractValidator<LoanListQuery>
{
    public LoanListQueryValidator()
    {
        RuleFor(x => x.TrangThai).IsInEnum().When(x => x.TrangThai.HasValue).WithMessage("Trạng thái phiếu không hợp lệ.");
        RuleFor(x => x.To).GreaterThanOrEqualTo(x => x.From!.Value)
            .When(x => x.From.HasValue && x.To.HasValue).WithMessage("Ngày kết thúc phải không nhỏ hơn ngày bắt đầu.");
    }
}

public class TaoPhieuMuonRequestValidator : AbstractValidator<TaoPhieuMuonRequest>
{
    public TaoPhieuMuonRequestValidator()
    {
        RuleFor(x => x.SoThe).NotEmpty().WithMessage("Số thẻ không được để trống.")
            .MaximumLength(20).WithMessage("Số thẻ tối đa 20 ký tự.");
        RuleFor(x => x.MaCaBiet).NotEmpty().WithMessage("Phải nhập ít nhất một mã cá biệt.")
            .Must(l => l.Count <= 20).WithMessage("Mỗi phiếu tối đa 20 cuốn.");
        RuleForEach(x => x.MaCaBiet).NotEmpty().WithMessage("Mã cá biệt không được để trống.")
            .MaximumLength(30).WithMessage("Mã cá biệt tối đa 30 ký tự.");
        RuleFor(x => x.MaCaBiet)
            .Must(l => l.Select(m => m?.Trim().ToUpperInvariant()).Distinct().Count() == l.Count)
            .When(x => x.MaCaBiet is { Count: > 0 }).WithMessage("Mã cá biệt bị nhập trùng trong cùng một phiếu.");
        RuleFor(x => x.GhiChu).MaximumLength(300).WithMessage("Ghi chú tối đa 300 ký tự.");
    }
}

public class TraSachRequestValidator : AbstractValidator<TraSachRequest>
{
    public TraSachRequestValidator()
    {
        RuleFor(x => x.MaCaBiet).NotEmpty().WithMessage("Mã cá biệt không được để trống.")
            .MaximumLength(30).WithMessage("Mã cá biệt tối đa 30 ký tự.");
        RuleFor(x => x.TinhTrang).IsInEnum().WithMessage("Tình trạng khi trả không hợp lệ.");
        // Tách hai rule: .When trong FluentValidation áp cho mọi validator đứng trước trong cùng chuỗi.
        RuleFor(x => x.PhanTramBoiThuong)
            .NotNull().When(x => x.TinhTrang == TinhTrangKhiTra.HuHong)
            .WithMessage("Phải nhập phần trăm bồi thường khi sách hư hỏng.");
        RuleFor(x => x.PhanTramBoiThuong)
            .InclusiveBetween(10, 100).When(x => x.PhanTramBoiThuong.HasValue)
            .WithMessage("Phần trăm bồi thường từ 10 đến 100.");
    }
}

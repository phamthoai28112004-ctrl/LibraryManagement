using FluentValidation;
using Library.Application.Features.BorrowRequests.Dtos;

namespace Library.Application.Features.BorrowRequests.Validators;

public class TaoYeuCauMuonRequestValidator : AbstractValidator<TaoYeuCauMuonRequest>
{
    public TaoYeuCauMuonRequestValidator()
    {
        RuleFor(x => x.MaDauSach).GreaterThan(0).WithMessage("Đầu sách không hợp lệ.");
    }
}

public class BorrowRequestListQueryValidator : AbstractValidator<BorrowRequestListQuery>
{
    public BorrowRequestListQueryValidator()
    {
        RuleFor(x => x.TrangThai).IsInEnum().When(x => x.TrangThai.HasValue).WithMessage("Trạng thái yêu cầu mượn không hợp lệ.");
    }
}

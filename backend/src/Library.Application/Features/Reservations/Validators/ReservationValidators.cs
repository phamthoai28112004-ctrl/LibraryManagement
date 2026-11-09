using FluentValidation;
using Library.Application.Features.Reservations.Dtos;

namespace Library.Application.Features.Reservations.Validators;

public class TaoDatTruocRequestValidator : AbstractValidator<TaoDatTruocRequest>
{
    public TaoDatTruocRequestValidator()
    {
        RuleFor(x => x.MaDauSach).GreaterThan(0).WithMessage("Đầu sách không hợp lệ.");
    }
}

public class ReservationListQueryValidator : AbstractValidator<ReservationListQuery>
{
    public ReservationListQueryValidator()
    {
        RuleFor(x => x.TrangThai).IsInEnum().When(x => x.TrangThai.HasValue).WithMessage("Trạng thái đặt trước không hợp lệ.");
    }
}

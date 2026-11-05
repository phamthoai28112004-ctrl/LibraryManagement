using FluentValidation;
using Library.Application.Abstractions;
using Library.Application.Common;
using Library.Application.Features.Catalog.Dtos;

namespace Library.Application.Features.Catalog.Validators;

public class CatalogListQueryValidator : AbstractValidator<CatalogListQuery>
{
    public CatalogListQueryValidator()
    {
        RuleFor(x => x.Keyword).MaximumLength(150).WithMessage("Từ khóa tối đa 150 ký tự.");
    }
}

public class LuuTacGiaRequestValidator : AbstractValidator<LuuTacGiaRequest>
{
    public LuuTacGiaRequestValidator(IClock clock)
    {
        RuleFor(x => x.TenTacGia).NotEmpty().WithMessage("Tên tác giả không được để trống.")
            .MaximumLength(150).WithMessage("Tên tác giả tối đa 150 ký tự.");
        // short? trong CSDL; năm sinh âm dành cho tác giả cổ đại nên chỉ chặn ngoài khoảng của smallint và năm tương lai.
        RuleFor(x => x.NamSinh)
            .Must(n => n is null || (n >= -3000 && n <= clock.Today.Year))
            .WithMessage("Năm sinh không hợp lệ.");
        RuleFor(x => x.QuocTich).MaximumLength(100).WithMessage("Quốc tịch tối đa 100 ký tự.");
    }
}

public class LuuTheLoaiRequestValidator : AbstractValidator<LuuTheLoaiRequest>
{
    public LuuTheLoaiRequestValidator()
    {
        RuleFor(x => x.TenTheLoai).NotEmpty().WithMessage("Tên thể loại không được để trống.")
            .MaximumLength(100).WithMessage("Tên thể loại tối đa 100 ký tự.");
        RuleFor(x => x.MoTa).MaximumLength(500).WithMessage("Mô tả tối đa 500 ký tự.");
    }
}

public class LuuNhaXuatBanRequestValidator : AbstractValidator<LuuNhaXuatBanRequest>
{
    public LuuNhaXuatBanRequestValidator()
    {
        RuleFor(x => x.TenNXB).NotEmpty().WithMessage("Tên nhà xuất bản không được để trống.")
            .MaximumLength(200).WithMessage("Tên nhà xuất bản tối đa 200 ký tự.");
        RuleFor(x => x.DiaChi).MaximumLength(300).WithMessage("Địa chỉ tối đa 300 ký tự.");
        RuleFor(x => x.SoDienThoai).MaximumLength(15).WithMessage("Số điện thoại tối đa 15 ký tự.").SoDienThoaiHopLe();
        RuleFor(x => x.Email).MaximumLength(100).WithMessage("Email tối đa 100 ký tự.")
            .EmailAddress().When(x => !string.IsNullOrEmpty(x.Email)).WithMessage("Email không đúng định dạng.");
    }
}

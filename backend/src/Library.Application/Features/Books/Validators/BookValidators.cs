using FluentValidation;
using Library.Application.Abstractions;
using Library.Application.Features.Books.Dtos;

namespace Library.Application.Features.Books.Validators;

public class BookListQueryValidator : AbstractValidator<BookListQuery>
{
    public BookListQueryValidator()
    {
        RuleFor(x => x.Keyword).MaximumLength(150).WithMessage("Từ khóa tối đa 150 ký tự.");
        RuleFor(x => x.Sort)
            .Must(s => string.IsNullOrEmpty(s) || BookListQuery.Sorts.All.Contains(s))
            .WithMessage("Cách sắp xếp không hợp lệ (newest, title, popular).");
        RuleFor(x => x.Year).InclusiveBetween(1000, 3000).When(x => x.Year.HasValue).WithMessage("Năm xuất bản không hợp lệ.");
    }
}

public class LuuDauSachRequestValidator : AbstractValidator<LuuDauSachRequest>
{
    public const int MaxTacGia = 20;
    private const decimal GiaBiaToiDa = 999_999_999_999m; // decimal(12,0)

    public LuuDauSachRequestValidator(IClock clock)
    {
        RuleFor(x => x.ISBN)
            .Must(Isbn.HopLe).WithMessage("ISBN không hợp lệ (cần 10 hoặc 13 ký tự, có thể có dấu gạch ngang).");

        RuleFor(x => x.TenSach).NotEmpty().WithMessage("Tên sách không được để trống.")
            .MaximumLength(300).WithMessage("Tên sách tối đa 300 ký tự.");

        RuleFor(x => x.MaTheLoai).GreaterThan(0).WithMessage("Phải chọn thể loại.");
        RuleFor(x => x.MaNXB).GreaterThan(0).When(x => x.MaNXB.HasValue).WithMessage("Nhà xuất bản không hợp lệ.");

        RuleFor(x => x.NamXuatBan)
            .Must(n => n is null || (n >= 1000 && n <= clock.Today.Year + 1))
            .WithMessage("Năm xuất bản không hợp lệ.");
        RuleFor(x => x.SoTrang).InclusiveBetween(1, 100_000).When(x => x.SoTrang.HasValue).WithMessage("Số trang phải lớn hơn 0.");
        RuleFor(x => x.NgonNgu).MaximumLength(50).WithMessage("Ngôn ngữ tối đa 50 ký tự.");

        RuleFor(x => x.GiaBia)
            .GreaterThanOrEqualTo(0).WithMessage("Giá bìa không được âm.")
            .LessThanOrEqualTo(GiaBiaToiDa).WithMessage("Giá bìa quá lớn.")
            .Must(g => g == decimal.Truncate(g)).WithMessage("Giá bìa phải là số nguyên (đồng).");

        RuleFor(x => x.MoTa).MaximumLength(10_000).WithMessage("Mô tả tối đa 10.000 ký tự.");

        RuleFor(x => x.MaTacGias).NotNull().WithMessage("Danh sách tác giả là bắt buộc (có thể rỗng).")
            .Must(l => l is null || l.Count <= MaxTacGia).WithMessage($"Tối đa {MaxTacGia} tác giả cho một đầu sách.");
        RuleForEach(x => x.MaTacGias).GreaterThan(0).WithMessage("Mã tác giả không hợp lệ.");
    }
}

public class TaoBanSaoRequestValidator : AbstractValidator<TaoBanSaoRequest>
{
    public TaoBanSaoRequestValidator(IClock clock)
    {
        RuleFor(x => x.SoLuong).InclusiveBetween(1, 50).WithMessage("Số lượng bản sao phải từ 1 đến 50.");
        RuleFor(x => x.ViTriKe).MaximumLength(50).WithMessage("Vị trí kệ tối đa 50 ký tự.");
        RuleFor(x => x.NgayNhap)
            .Must(d => d is null || d.Value <= clock.Today)
            .WithMessage("Ngày nhập không được ở tương lai.");
    }
}

public class CapNhatBanSaoRequestValidator : AbstractValidator<CapNhatBanSaoRequest>
{
    public CapNhatBanSaoRequestValidator()
    {
        RuleFor(x => x.ViTriKe).MaximumLength(50).WithMessage("Vị trí kệ tối đa 50 ký tự.");
        RuleFor(x => x.GhiChu).MaximumLength(300).WithMessage("Ghi chú tối đa 300 ký tự.");
        RuleFor(x => x.TrangThai).IsInEnum().WithMessage("Trạng thái bản sao không hợp lệ.");
    }
}

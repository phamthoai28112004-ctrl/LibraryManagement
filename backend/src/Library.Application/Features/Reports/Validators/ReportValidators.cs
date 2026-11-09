using FluentValidation;
using Library.Application.Features.Reports.Dtos;

namespace Library.Application.Features.Reports.Validators;

public class LoanReportQueryValidator : AbstractValidator<LoanReportQuery>
{
    public LoanReportQueryValidator()
    {
        RuleFor(x => x.GroupBy).Must(ReportRules.GroupByHopLe).WithMessage(ReportRules.LoiGroupBy);
    }
}

public class TopBooksReportQueryValidator : AbstractValidator<TopBooksReportQuery>
{
    public TopBooksReportQueryValidator()
    {
        RuleFor(x => x.Top).InclusiveBetween(1, ReportDefaults.TopMax).WithMessage(ReportRules.LoiTop);
    }
}

public class ReportExportQueryValidator : AbstractValidator<ReportExportQuery>
{
    public ReportExportQueryValidator()
    {
        RuleFor(x => x.Type).Must(t => t is "loans" or "top-books" or "overdue" or "fees")
            .WithMessage("Loại báo cáo phải là loans, top-books, overdue hoặc fees.");
        RuleFor(x => x.GroupBy).Must(ReportRules.GroupByHopLe).WithMessage(ReportRules.LoiGroupBy);
        RuleFor(x => x.Top).InclusiveBetween(1, ReportDefaults.TopMax).WithMessage(ReportRules.LoiTop);
    }
}

internal static class ReportRules
{
    public const string LoiGroupBy = "Kiểu nhóm phải là day hoặc month.";
    public static readonly string LoiTop = $"Số lượng phải từ 1 đến {ReportDefaults.TopMax}.";

    public static bool GroupByHopLe(string? groupBy) => groupBy is null or "day" or "month";
}

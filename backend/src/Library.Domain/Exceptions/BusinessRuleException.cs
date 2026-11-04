namespace Library.Domain.Exceptions;

/// <summary>Vi phạm quy tắc nghiệp vụ hoặc dữ liệu không hợp lệ (HTTP 400).</summary>
public class BusinessRuleException : DomainException
{
    public IReadOnlyList<string> Errors { get; }

    public BusinessRuleException(string message) : base(message) => Errors = [message];

    public BusinessRuleException(string message, IEnumerable<string> errors) : base(message) => Errors = errors.ToList();
}

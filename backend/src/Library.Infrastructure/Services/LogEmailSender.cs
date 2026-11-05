using Library.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace Library.Infrastructure.Services;

/// <summary>Development: không gửi thật, chỉ ghi nội dung email ra log để copy liên kết thử.</summary>
public class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[Email giả lập] Đến: {To} | Tiêu đề: {Subject}\n{Body}", to, subject, htmlBody);
        return Task.CompletedTask;
    }
}

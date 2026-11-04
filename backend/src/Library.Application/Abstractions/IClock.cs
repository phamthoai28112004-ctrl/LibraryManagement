namespace Library.Application.Abstractions;

/// <summary>Nguồn thời gian duy nhất của hệ thống; không gọi DateTime.Now/UtcNow trực tiếp.</summary>
public interface IClock
{
    /// <summary>Thời điểm hiện tại (UTC) — dùng cho cột datetime2.</summary>
    DateTime UtcNow { get; }

    /// <summary>Ngày hiện tại theo múi giờ Asia/Ho_Chi_Minh — dùng cho cột date.</summary>
    DateOnly Today { get; }
}

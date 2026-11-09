namespace Library.Application.Common;

/// <summary>Quy đổi giữa ngày Việt Nam (cột date) và thời điểm UTC (cột datetime2). Việt Nam là UTC+7, không có giờ mùa hè.</summary>
public static class VnTime
{
    /// <summary>Dùng trong biểu thức LINQ khi cần nhóm cột UTC theo ngày VN ở phía CSDL.</summary>
    public const int OffsetHours = 7;

    private static readonly TimeSpan Offset = TimeSpan.FromHours(OffsetHours);

    /// <summary>0h ngày VN → UTC. Dùng làm cận dưới (bao gồm) khi lọc theo ngày.</summary>
    public static DateTime DauNgayUtc(DateOnly ngayVn) => ngayVn.ToDateTime(TimeOnly.MinValue) - Offset;

    /// <summary>0h ngày kế tiếp → UTC. Dùng làm cận trên (không bao gồm) khi lọc "đến hết ngày".</summary>
    public static DateTime CuoiNgayUtc(DateOnly ngayVn) => DauNgayUtc(ngayVn.AddDays(1));

    public static DateOnly NgayVn(DateTime utc) => DateOnly.FromDateTime(utc + Offset);
}

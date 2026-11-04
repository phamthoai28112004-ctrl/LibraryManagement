using Library.Application.Abstractions;

namespace Library.Infrastructure.Services;

public class SystemClock : IClock
{
    private static readonly TimeZoneInfo VietnamZone = FindVietnamZone();

    public DateTime UtcNow => DateTime.UtcNow;

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, VietnamZone));

    private static TimeZoneInfo FindVietnamZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); }
    }
}

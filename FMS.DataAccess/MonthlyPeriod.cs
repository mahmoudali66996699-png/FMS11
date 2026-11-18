
namespace FMS.DataAccess;

public static class MonthlyPeriod
{
    public static (DateTime StartUtc, DateTime EndUtc) Current()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Jordan Standard Time");
        var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone);
        var start = new DateTime(now.Year, now.Month, 1);
        return (TimeZoneInfo.ConvertTimeToUtc(start, zone), TimeZoneInfo.ConvertTimeToUtc(start.AddMonths(1), zone));
    }
}

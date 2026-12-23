using Hub.Business.Identity;

namespace Hub.Business.Coverages;

/// <summary>Obtiene la fecha civil de Costa Rica a partir del reloj del servidor.</summary>
public sealed class LocalDateProvider(IClock clock, Func<string, TimeZoneInfo>? findTimeZone = null)
{
    private const string TimeZoneId = "America/Costa_Rica";
    private readonly Func<string, TimeZoneInfo> _findTimeZone = findTimeZone ?? TimeZoneInfo.FindSystemTimeZoneById;

    public DateOnly Today()
    {
        var zone = _findTimeZone(TimeZoneId);
        var local = TimeZoneInfo.ConvertTime(clock.UtcNow, zone);
        return DateOnly.FromDateTime(local.DateTime);
    }
}

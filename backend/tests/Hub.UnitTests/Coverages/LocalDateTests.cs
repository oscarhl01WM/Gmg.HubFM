using Hub.Business.Coverages;
using Hub.Business.Identity;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class LocalDateTests
{
    [Theory]
    [InlineData("2026-12-23T05:59:59+00:00", 2026, 12, 22)]
    [InlineData("2026-12-23T06:00:00+00:00", 2026, 12, 23)]
    public void CurrentDate_UsesCostaRicaCalendar(string now, int year, int month, int day)
    {
        var provider = new LocalDateProvider(new FixedClock(DateTimeOffset.Parse(now)));
        Assert.Equal(new DateOnly(year, month, day), provider.Today());
    }

    [Fact]
    public void CurrentDate_PropagatesTimeZoneFailure()
    {
        var provider = new LocalDateProvider(new FixedClock(DateTimeOffset.UnixEpoch),
            _ => throw new TimeZoneNotFoundException());
        Assert.Throws<TimeZoneNotFoundException>(() => provider.Today());
    }

    private sealed record FixedClock(DateTimeOffset UtcNow) : IClock;
}

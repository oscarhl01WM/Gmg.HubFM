using Hub.Business.Identity;

namespace Hub.Api.Observability;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

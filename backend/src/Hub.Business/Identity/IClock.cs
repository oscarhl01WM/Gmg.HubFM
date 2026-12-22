namespace Hub.Business.Identity;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

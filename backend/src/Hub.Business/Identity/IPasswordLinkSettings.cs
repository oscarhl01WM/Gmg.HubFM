namespace Hub.Business.Identity;

public interface IPasswordLinkSettings
{
    Task<TimeSpan> GetLifetimeAsync(CancellationToken cancellationToken);
}

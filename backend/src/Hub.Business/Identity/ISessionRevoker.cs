namespace Hub.Business.Identity;

public interface ISessionRevoker
{
    Task RevokeAllAsync(Guid accountId, CancellationToken cancellationToken);
}

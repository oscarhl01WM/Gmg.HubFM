namespace Hub.Business.Authorization;

public interface ICoverageAuthorizationReader
{
    Task<bool> HasActiveCoverageAsync(
        Guid delegateAccountId,
        Guid portfolioOwnerAccountId,
        DateOnly localDate,
        CancellationToken cancellationToken);
}

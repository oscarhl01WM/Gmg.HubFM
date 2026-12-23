namespace Hub.Business.Authorization;

public sealed record CoverageAuthorizationMatch(Guid CoverageId, Guid CreatedByAccountId, DateTimeOffset CreatedAtUtc);

public interface ICoverageAuthorizationReader
{
    Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(
        Guid delegateAccountId,
        Guid portfolioOwnerAccountId,
        DateOnly localDate,
        CancellationToken cancellationToken);
}

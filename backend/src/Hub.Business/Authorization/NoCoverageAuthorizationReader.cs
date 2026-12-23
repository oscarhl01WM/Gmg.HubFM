namespace Hub.Business.Authorization;

/// <summary>AUTH-03 replaces this fail-closed provider when coverage storage is delivered.</summary>
public sealed class NoCoverageAuthorizationReader : ICoverageAuthorizationReader
{
    public Task<bool> HasActiveCoverageAsync(
        Guid delegateAccountId,
        Guid portfolioOwnerAccountId,
        DateOnly localDate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(false);
    }
}

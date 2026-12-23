namespace Hub.Business.Authorization;

/// <summary>Sustituto que niega cobertura cuando no se dispone de un proveedor.</summary>
public sealed class NoCoverageAuthorizationReader : ICoverageAuthorizationReader
{
    public Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(Guid delegateAccountId, Guid portfolioOwnerAccountId,
        DateOnly localDate, CancellationToken cancellationToken) => Task.FromResult<CoverageAuthorizationMatch?>(null);
}

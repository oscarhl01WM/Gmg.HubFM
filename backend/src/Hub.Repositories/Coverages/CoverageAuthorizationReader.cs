using Hub.Business.Authorization;
using Hub.Models.Enums;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hub.Repositories.Coverages;

public sealed class CoverageAuthorizationReader(HubDbContext db) : ICoverageAuthorizationReader
{
    public Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(Guid delegateAccountId, Guid portfolioOwnerAccountId,
        DateOnly localDate, CancellationToken cancellationToken) =>
        db.Coverages.AsNoTracking()
            .Where(x => x.DelegateAccountId == delegateAccountId && x.CoveredAccountId == portfolioOwnerAccountId &&
                x.RevokedAtUtc == null && x.StartDate <= localDate && x.EndDate >= localDate)
            .Where(x => db.Accounts.Any(a => a.Id == x.CoveredAccountId && a.Role == UserRole.Coordination))
            .Where(x => db.Accounts.Any(a => a.Id == x.DelegateAccountId && a.Role == UserRole.Coordination && a.Status == UserAccountStatus.Active))
            .OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id)
            .Select(x => new CoverageAuthorizationMatch(x.Id, x.CreatedByAccountId, x.CreatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);
}

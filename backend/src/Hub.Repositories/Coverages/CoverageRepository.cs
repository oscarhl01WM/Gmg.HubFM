using Hub.Business.Coverages;
using Hub.Models.Coverages;
using Hub.Models.Enums;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hub.Repositories.Coverages;

public sealed class CoverageRepository(HubDbContext db) : ICoverageRepository
{
    public Task<Coverage?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Coverages.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<CoveragePage<Coverage>> ListAsync(CoverageView view, Guid actorId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.Coverages.AsNoTracking().AsQueryable();
        query = view switch
        {
            CoverageView.Owned => query.Where(x => x.CoveredAccountId == actorId),
            CoverageView.Received => query.Where(x => x.DelegateAccountId == actorId),
            CoverageView.All => query,
            _ => throw new ArgumentOutOfRangeException(nameof(view)),
        };
        var count = await query.CountAsync(cancellationToken);
        var skip = ((long)page - 1) * pageSize;
        var items = skip > int.MaxValue ? [] : await query.OrderByDescending(x => x.CreatedAtUtc).ThenBy(x => x.Id)
            .Skip((int)skip).Take(pageSize).ToListAsync(cancellationToken);
        return new(items, page, pageSize, count);
    }

    public async Task<CoveragePage<CoveragePerson>> CandidatesAsync(CandidatePurpose purpose, Guid? excludedId,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.Accounts.AsNoTracking().Where(x => x.Role == UserRole.Coordination);
        if (purpose == CandidatePurpose.Delegate) query = query.Where(x => x.Status == UserAccountStatus.Active && x.Id != excludedId);
        else if (purpose != CandidatePurpose.Owner) throw new ArgumentOutOfRangeException(nameof(purpose));
        var count = await query.CountAsync(cancellationToken);
        var skip = ((long)page - 1) * pageSize;
        var items = skip > int.MaxValue ? [] : await query.OrderBy(x => x.Email).ThenBy(x => x.Id)
            .Skip((int)skip).Take(pageSize).Select(x => new CoveragePerson(x.Id, x.Email)).ToListAsync(cancellationToken);
        return new(items, page, pageSize, count);
    }

    public async Task<CoveragePage<CoverageChange>> HistoryAsync(Guid coverageId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = db.CoverageChanges.AsNoTracking().Where(x => x.CoverageId == coverageId);
        var count = await query.CountAsync(cancellationToken);
        var skip = ((long)page - 1) * pageSize;
        var items = skip > int.MaxValue ? [] : await query.OrderByDescending(x => x.OccurredAtUtc).ThenBy(x => x.Id)
            .Skip((int)skip).Take(pageSize).ToListAsync(cancellationToken);
        return new(items, page, pageSize, count);
    }

    public async Task AddAsync(Coverage coverage, CancellationToken cancellationToken) =>
        await db.Coverages.AddAsync(coverage, cancellationToken);
    public async Task AddChangeAsync(CoverageChange change, CancellationToken cancellationToken) =>
        await db.CoverageChanges.AddAsync(change, cancellationToken);
    public void SetExpectedVersion(Coverage coverage, byte[] version) =>
        db.Entry(coverage).Property(x => x.RowVersion).OriginalValue = version;
}

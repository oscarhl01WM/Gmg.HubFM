using Hub.Business.Coverages;
using Hub.Business.Identity;
using Hub.Models.Coverages;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Microsoft.EntityFrameworkCore;

namespace Hub.UnitTests.Coverages;

internal sealed class CoverageTestFixture : IUserAccountRepository, ICoverageRepository, ICoverageUnitOfWork, ISecurityEventSink, IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
    public Dictionary<Guid, UserAccount> Accounts { get; } = [];
    public List<Coverage> Coverages { get; } = [];
    public List<CoverageChange> Changes { get; } = [];
    public List<SecurityEvent> Events { get; } = [];
    public int ExpectedVersionChecks { get; private set; }
    public ManageCoverageService Service => new(this, this, this, this, this, new LocalDateProvider(this));
    public UserAccount AddAccount(UserRole role = UserRole.Coordination, UserAccountStatus status = UserAccountStatus.Active)
    {
        var account = new UserAccount { Id = Guid.NewGuid(), Email = $"{Guid.NewGuid():N}@example.test", Role = role,
            Status = status, PasswordHash = "synthetic", CreatedAtUtc = UtcNow };
        Accounts.Add(account.Id, account);
        return account;
    }
    public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Accounts.GetValueOrDefault(id));
    public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<Coverage?> FindAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Coverages.SingleOrDefault(x => x.Id == id));
    public Task<CoveragePage<Coverage>> ListAsync(CoverageView view, Guid actorId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var filtered = Coverages.Where(x => view == CoverageView.All || (view == CoverageView.Owned && x.CoveredAccountId == actorId) ||
            (view == CoverageView.Received && x.DelegateAccountId == actorId)).ToList();
        return Task.FromResult(new CoveragePage<Coverage>(filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, filtered.Count));
    }
    public Task<CoveragePage<CoveragePerson>> CandidatesAsync(CandidatePurpose purpose, Guid? excludedId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var filtered = Accounts.Values.Where(x => x.Role == UserRole.Coordination &&
            (purpose == CandidatePurpose.Owner || (x.Status == UserAccountStatus.Active && x.Id != excludedId)))
            .Select(x => new CoveragePerson(x.Id, x.Email)).ToList();
        return Task.FromResult(new CoveragePage<CoveragePerson>(filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, filtered.Count));
    }
    public Task<CoveragePage<CoverageChange>> HistoryAsync(Guid coverageId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var filtered = Changes.Where(x => x.CoverageId == coverageId).ToList();
        return Task.FromResult(new CoveragePage<CoverageChange>(filtered.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, filtered.Count));
    }
    public Task AddAsync(Coverage coverage, CancellationToken cancellationToken) { typeof(Coverage).GetProperty(nameof(Coverage.RowVersion))!.SetValue(coverage, new byte[] { 1 }); Coverages.Add(coverage); return Task.CompletedTask; }
    public Task AddChangeAsync(CoverageChange change, CancellationToken cancellationToken) { Changes.Add(change); return Task.CompletedTask; }
    public void SetExpectedVersion(Coverage coverage, byte[] version) { ExpectedVersionChecks++; if (!coverage.RowVersion.SequenceEqual(version)) throw new DbUpdateConcurrencyException(); }
    public async Task<CoverageResult<T>> ExecuteAsync<T>(Func<CancellationToken, Task<CoverageResult<T>>> operation, CancellationToken cancellationToken)
    {
        try { return await operation(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return CoverageResult<T>.Failure(CoverageResultCode.Conflict); }
    }
    public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) { securityEvent.ValidateForWrite(); Events.Add(securityEvent); return Task.CompletedTask; }
}

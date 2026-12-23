using Hub.Business.Coverages;
using Hub.Models.Coverages;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Hub.Repositories.Coverages;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class CoverageRepositoryTests
{
    [Fact]
    public async Task OwnedList_FiltersBeforeCountingAndPaging()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var first = new Coverage(owner, Guid.NewGuid(), owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UtcNow);
        var hidden = new Coverage(other, Guid.NewGuid(), other, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UtcNow);
        db.Coverages.AddRange(first, hidden);
        db.Entry(first).Property(x => x.RowVersion).CurrentValue = [1];
        db.Entry(hidden).Property(x => x.RowVersion).CurrentValue = [2];
        await db.SaveChangesAsync();
        var page = await new CoverageRepository(db).ListAsync(CoverageView.Owned, owner, 1, 50, default);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(first.Id, Assert.Single(page.Items).Id);
    }
    [Fact]
    public async Task Candidates_IncludeOnlyEligibleDelegatesAndExcludeOwner()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = new UserAccount { Id = Guid.NewGuid(), Email = "owner@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        var inactive = new UserAccount { Id = Guid.NewGuid(), Email = "inactive@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Deactivated, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        var active = new UserAccount { Id = Guid.NewGuid(), Email = "active@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        db.Accounts.AddRange(owner, inactive, active);
        await db.SaveChangesAsync();
        var page = await new CoverageRepository(db).CandidatesAsync(CandidatePurpose.Delegate, owner.Id, 1, 50, default);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(active.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task HistoryFiltersByCoverageAndStoresSnapshots()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = Guid.NewGuid();
        var first = new Coverage(owner, Guid.NewGuid(), owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UnixEpoch);
        var other = new Coverage(owner, Guid.NewGuid(), owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UnixEpoch);
        var repository = new CoverageRepository(db);
        await repository.AddAsync(first, default);
        await repository.AddAsync(other, default);
        db.Entry(first).Property(x => x.RowVersion).CurrentValue = [1];
        db.Entry(other).Property(x => x.RowVersion).CurrentValue = [2];
        await repository.AddChangeAsync(CoverageChange.Create(first, owner, Guid.NewGuid(), DateTimeOffset.UnixEpoch, CoverageChangeAction.Created), default);
        await repository.AddChangeAsync(CoverageChange.Create(other, owner, Guid.NewGuid(), DateTimeOffset.UnixEpoch, CoverageChangeAction.Created), default);
        await db.SaveChangesAsync();
        var page = await repository.HistoryAsync(first.Id, 1, 50, default);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(first.Id, Assert.Single(page.Items).CoverageId);
        Assert.NotNull(await repository.FindAsync(first.Id, default));
        Assert.Null(await repository.FindAsync(Guid.NewGuid(), default));
    }
    [Fact]
    public async Task EmptyPagesRetainFilteredTotalAndInvalidScopeFails()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = Guid.NewGuid();
        var coverage = new Coverage(owner, Guid.NewGuid(), owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UnixEpoch);
        db.Coverages.Add(coverage);
        db.Entry(coverage).Property(x => x.RowVersion).CurrentValue = [1];
        await db.SaveChangesAsync();
        var repository = new CoverageRepository(db);
        var page = await repository.ListAsync(CoverageView.Owned, owner, 2, 1, default);
        Assert.Empty(page.Items);
        Assert.Equal(1, page.TotalCount);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => repository.ListAsync((CoverageView)99, owner, 1, 1, default));
    }

    [Fact]
    public void ExpectedVersionIsAppliedToTrackedCoverage()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        using var db = new HubDbContext(options);
        var owner = Guid.NewGuid();
        var coverage = new Coverage(owner, Guid.NewGuid(), owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UnixEpoch);
        db.Coverages.Attach(coverage);
        new CoverageRepository(db).SetExpectedVersion(coverage, [2]);
        Assert.Equal(new byte[] { 2 }, db.Entry(coverage).Property(x => x.RowVersion).OriginalValue);
    }
}

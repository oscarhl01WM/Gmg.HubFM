using Hub.Models.Coverages;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Hub.Repositories.Coverages;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class CoverageAuthorizationReaderTests
{
    [Fact]
    public async Task RevokedCoverageIsNotSelected()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = new UserAccount { Id = Guid.NewGuid(), Email = "owner@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UtcNow };
        var delegated = new UserAccount { Id = Guid.NewGuid(), Email = "delegate@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UtcNow };
        var coverage = new Coverage(owner.Id, delegated.Id, owner.Id, new(2026, 1, 1), new(2026, 12, 31), DateTimeOffset.UtcNow);
        coverage.Revoke(owner.Id, DateTimeOffset.UtcNow);
        db.Accounts.AddRange(owner, delegated);
        db.Coverages.Add(coverage);
        db.Entry(coverage).Property(x => x.RowVersion).CurrentValue = [1];
        await db.SaveChangesAsync();
        var selected = await new CoverageAuthorizationReader(db).FindActiveCoverageAsync(delegated.Id, owner.Id, new(2026, 12, 23), default);
        Assert.Null(selected);
    }
    [Theory]
    [InlineData(UserAccountStatus.Active, true)]
    [InlineData(UserAccountStatus.Deactivated, false)]
    [InlineData(UserAccountStatus.PendingInitialPassword, false)]
    public async Task DelegateStateAndInclusiveDatesDetermineEligibility(UserAccountStatus status, bool expected)
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = new UserAccount { Id = Guid.NewGuid(), Email = "owner@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Deactivated, CreatedAtUtc = DateTimeOffset.UtcNow };
        var delegated = new UserAccount { Id = Guid.NewGuid(), Email = "delegate@example.test", Role = UserRole.Coordination, Status = status, CreatedAtUtc = DateTimeOffset.UtcNow };
        var start = new DateOnly(2026, 12, 20);
        var end = new DateOnly(2026, 12, 23);
        var coverage = new Coverage(owner.Id, delegated.Id, owner.Id, start, end, DateTimeOffset.UtcNow);
        db.Accounts.AddRange(owner, delegated);
        db.Coverages.Add(coverage);
        db.Entry(coverage).Property(x => x.RowVersion).CurrentValue = [1];
        await db.SaveChangesAsync();
        var reader = new CoverageAuthorizationReader(db);
        Assert.Equal(expected, (await reader.FindActiveCoverageAsync(delegated.Id, owner.Id, start, default)) is not null);
        Assert.Equal(expected, (await reader.FindActiveCoverageAsync(delegated.Id, owner.Id, end, default)) is not null);
        Assert.Null(await reader.FindActiveCoverageAsync(delegated.Id, owner.Id, end.AddDays(1), default));
    }

    [Fact]
    public async Task LatestCreatedEligibleCoverageIsChosen()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = new UserAccount { Id = Guid.NewGuid(), Email = "owner@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        var delegated = new UserAccount { Id = Guid.NewGuid(), Email = "delegate@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        var old = new Coverage(owner.Id, delegated.Id, owner.Id, new(2026, 1, 1), new(2026, 12, 31), DateTimeOffset.UnixEpoch);
        var recent = new Coverage(owner.Id, delegated.Id, owner.Id, new(2026, 1, 1), new(2026, 12, 31), DateTimeOffset.UnixEpoch.AddDays(1));
        db.Accounts.AddRange(owner, delegated);
        db.Coverages.AddRange(old, recent);
        db.Entry(old).Property(x => x.RowVersion).CurrentValue = [1];
        db.Entry(recent).Property(x => x.RowVersion).CurrentValue = [2];
        await db.SaveChangesAsync();
        var match = await new CoverageAuthorizationReader(db).FindActiveCoverageAsync(delegated.Id, owner.Id, new(2026, 12, 23), default);
        Assert.Equal(recent.Id, match!.CoverageId);
    }
    [Fact]
    public async Task EqualCreationTimesUseStableIdentifierOrder()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = new UserAccount { Id = Guid.NewGuid(), Email = "owner@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        var delegated = new UserAccount { Id = Guid.NewGuid(), Email = "delegate@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        var first = new Coverage(owner.Id, delegated.Id, owner.Id, new(2026, 1, 1), new(2026, 12, 31), DateTimeOffset.UnixEpoch);
        var second = new Coverage(owner.Id, delegated.Id, owner.Id, new(2026, 1, 1), new(2026, 12, 31), DateTimeOffset.UnixEpoch);
        db.Accounts.AddRange(owner, delegated);
        db.Coverages.AddRange(first, second);
        db.Entry(first).Property(x => x.RowVersion).CurrentValue = [1];
        db.Entry(second).Property(x => x.RowVersion).CurrentValue = [2];
        await db.SaveChangesAsync();
        var reader = new CoverageAuthorizationReader(db);
        var expected = new[] { first.Id, second.Id }.Order().First();
        Assert.Equal(expected, (await reader.FindActiveCoverageAsync(delegated.Id, owner.Id, new(2026, 12, 23), default))!.CoverageId);
    }
}

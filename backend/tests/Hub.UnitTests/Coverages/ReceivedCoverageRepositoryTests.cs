using Hub.Business.Coverages;
using Hub.Models.Coverages;
using Hub.Repositories.Coverages;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class ReceivedCoverageRepositoryTests
{
    [Fact]
    public async Task ReceivedListCountsOnlyTheCurrentDelegate()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var owner = Guid.NewGuid(); var delegated = Guid.NewGuid();
        var first = new Coverage(owner, delegated, owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UnixEpoch);
        var other = new Coverage(owner, Guid.NewGuid(), owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UnixEpoch);
        db.Coverages.AddRange(first, other);
        db.Entry(first).Property(x => x.RowVersion).CurrentValue = [1];
        db.Entry(other).Property(x => x.RowVersion).CurrentValue = [2];
        await db.SaveChangesAsync();
        var page = await new CoverageRepository(db).ListAsync(CoverageView.Received, delegated, 1, 10, default);
        Assert.Equal(1, page.TotalCount);
        Assert.Equal(first.Id, Assert.Single(page.Items).Id);
    }
}

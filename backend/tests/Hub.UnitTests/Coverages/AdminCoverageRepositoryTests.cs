using Hub.Business.Coverages;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Hub.Repositories.Coverages;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class AdminCoverageRepositoryTests
{
    [Theory]
    [InlineData(UserAccountStatus.Active)]
    [InlineData(UserAccountStatus.Deactivated)]
    [InlineData(UserAccountStatus.PendingInitialPassword)]
    [InlineData(UserAccountStatus.PendingReactivation)]
    public async Task OwnerCandidatesIncludeAllCoordinationStates(UserAccountStatus status)
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new HubDbContext(options);
        var account = new UserAccount { Id = Guid.NewGuid(), Email = "account@example.test", Role = UserRole.Coordination, Status = status, CreatedAtUtc = DateTimeOffset.UnixEpoch };
        db.Accounts.Add(account);
        await db.SaveChangesAsync();
        var result = await new CoverageRepository(db).CandidatesAsync(CandidatePurpose.Owner, null, 1, 50, default);
        Assert.Equal(account.Id, Assert.Single(result.Items).Id);
    }
}

using Hub.Models.Enums;
using Hub.Models.Identity;
using Hub.Repositories.Identity;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class SecurityEventRepositoryTests
{
    [Fact]
    public async Task AppendAsync_PersistsEventAcrossDbContextInstances()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<HubDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var securityEvent = new SecurityEvent(
            null,
            SecurityEventAction.SignIn,
            SecurityEventOutcome.Denied,
            DateTimeOffset.UnixEpoch);

        await using (var db = new HubDbContext(options))
            await new SecurityEventRepository(db).AppendAsync(securityEvent, default);

        await using var verification = new HubDbContext(options);
        var stored = await verification.SecurityEvents.SingleAsync();
        Assert.Equal(securityEvent.Id, stored.Id);
        Assert.Equal(SecurityEventAction.SignIn, stored.Action);
        Assert.Equal(SecurityEventOutcome.Denied, stored.Outcome);
    }

    [Fact]
    public async Task AppendAsync_RejectsAuthorizationEventWithoutRequiredContext()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        var securityEvent = new SecurityEvent(
            Guid.NewGuid(),
            SecurityEventAction.BusinessReadDenied,
            SecurityEventOutcome.Denied,
            DateTimeOffset.UnixEpoch);

        await using var db = new HubDbContext(options);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new SecurityEventRepository(db).AppendAsync(securityEvent, default));
    }
}

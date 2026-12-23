using Hub.Business.Authorization;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Authorization;

public sealed class BusinessBatchAuthorizationServiceTests
{
    [Fact]
    public async Task EachStudentRecordReceivesAnIndependentDecision()
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.Coordination);
        var ownId = Guid.NewGuid();
        var foreignId = Guid.NewGuid();
        var contexts = new[]
        {
            new BusinessAuthorizationContext(coordinator.Id, ProtectedBusinessAction.Mutate, ownId,
                BusinessLifecycleState.Active, coordinator.Id, new DateOnly(2026, 12, 22), "Student"),
            new BusinessAuthorizationContext(coordinator.Id, ProtectedBusinessAction.Mutate, foreignId,
                BusinessLifecycleState.Active, owner.Id, new DateOnly(2026, 12, 22), "Student"),
        };

        var results = await new BusinessBatchAuthorizationService(fixture.Service).AuthorizeAsync(contexts, default);

        Assert.Equal(2, results.Count);
        Assert.Equal(ownId, results[0].BusinessId);
        Assert.True(results[0].Decision.Allowed);
        Assert.Equal(foreignId, results[1].BusinessId);
        Assert.False(results[1].Decision.Allowed);
        Assert.Equal(2, fixture.Events.Count);
    }

    [Fact]
    public async Task CancellationStopsBatchAndDoesNotReuseAnotherItemDecision()
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var service = new BusinessBatchAuthorizationService(fixture.Service);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.AuthorizeAsync(
            [new BusinessAuthorizationContext(coordinator.Id, ProtectedBusinessAction.Read, Guid.NewGuid(),
                BusinessLifecycleState.Unknown, null, null, "Student")], cancellation.Token));
        Assert.Empty(fixture.Events);
    }
}

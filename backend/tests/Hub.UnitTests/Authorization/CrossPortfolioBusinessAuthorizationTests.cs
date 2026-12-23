using Hub.Business.Authorization;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Authorization;

public sealed class CrossPortfolioBusinessAuthorizationTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task CrossPortfolioPermissionIsReadFromCurrentAccountForEachDecision(bool permission, bool expected)
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var actor = fixture.AddAccount(UserRole.Coordination, canEditAcrossPortfolios: permission);
        var owner = fixture.AddAccount(UserRole.Coordination);

        var decision = await fixture.Service.AuthorizeAsync(new(actor.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner.Id, new DateOnly(2026, 12, 22)), default);

        Assert.Equal(expected, decision.Allowed);
        Assert.Equal(expected ? AuthorizationBasis.CrossPortfolioPermission : AuthorizationBasis.Denied,
            decision.AuthorizationBasis);
    }

    [Fact]
    public async Task CrossPortfolioPermissionDoesNotAllowHistoricalBusiness()
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var actor = fixture.AddAccount(UserRole.Coordination, canEditAcrossPortfolios: true);

        var decision = await fixture.Service.AuthorizeAsync(new(actor.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Excluded, null, new DateOnly(2026, 12, 22)), default);

        Assert.False(decision.Allowed);
        Assert.Equal(AuthorizationReasonCode.HistoricalBusiness, decision.ReasonCode);
    }
}

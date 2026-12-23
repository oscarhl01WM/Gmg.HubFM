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
    [Fact]
    public async Task CrossPortfolioPermissionTakesPriorityOverCoverage()
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var actor = fixture.AddAccount(UserRole.Coordination, canEditAcrossPortfolios: true);
        var owner = fixture.AddAccount(UserRole.Coordination);
        fixture.CoveredDates.Add(new DateOnly(2026, 12, 22));
        var decision = await fixture.Service.AuthorizeAsync(new(actor.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner.Id, new DateOnly(2026, 12, 22)), default);
        Assert.Equal(AuthorizationBasis.CrossPortfolioPermission, decision.AuthorizationBasis);
        Assert.Null(decision.CoverageId);
    }
    [Fact]
    public async Task OwnPortfolioTakesPriorityOverCrossPortfolioPermission()
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var actor = fixture.AddAccount(UserRole.Coordination, canEditAcrossPortfolios: true);
        var decision = await fixture.Service.AuthorizeAsync(new(actor.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, actor.Id, null), default);
        Assert.Equal(AuthorizationBasis.OwnPortfolio, decision.AuthorizationBasis);
        Assert.Null(decision.CoverageId);
    }
}

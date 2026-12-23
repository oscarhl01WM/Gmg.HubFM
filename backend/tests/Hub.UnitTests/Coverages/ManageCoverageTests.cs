using Hub.Business.Coverages;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class ManageCoverageTests
{
    private static readonly DateOnly Start = new(2026, 12, 20);
    private static readonly DateOnly End = new(2026, 12, 25);

    [Fact]
    public async Task CoordinationCanCreateCoverageOnOwnPortfolioAndAuditIt()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var result = await f.Service.CreateAsync(owner.Id, new(owner.Id, delegated.Id, Start, End), default);
        Assert.Equal(CoverageResultCode.Success, result.Code);
        Assert.Equal(owner.Id, Assert.Single(f.Coverages).CoveredAccountId);
        Assert.Single(f.Changes);
        Assert.Equal(SecurityEventAction.CoverageCreated, Assert.Single(f.Events).Action);
    }

    [Fact]
    public async Task CoordinationCannotCreateForAnotherPortfolio()
    {
        var f = new CoverageTestFixture();
        var actor = f.AddAccount();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var result = await f.Service.CreateAsync(actor.Id, new(owner.Id, delegated.Id, Start, End), default);
        Assert.Equal(CoverageResultCode.NotAuthorized, result.Code);
        Assert.Empty(f.Coverages);
    }

    [Theory]
    [InlineData(UserAccountStatus.Deactivated)]
    [InlineData(UserAccountStatus.PendingInitialPassword)]
    [InlineData(UserAccountStatus.PendingReactivation)]
    public async Task AdminMayCoverInactiveOrPendingCoordination(UserAccountStatus status)
    {
        var f = new CoverageTestFixture();
        var admin = f.AddAccount(UserRole.SuperAdmin);
        var owner = f.AddAccount(status: status);
        var delegated = f.AddAccount();
        var result = await f.Service.CreateAsync(admin.Id, new(owner.Id, delegated.Id, Start, End), default);
        Assert.Equal(CoverageResultCode.Success, result.Code);
    }

    [Fact]
    public async Task InactiveDelegateAndInvalidRangesAreRejected()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var inactive = f.AddAccount(status: UserAccountStatus.Deactivated);
        Assert.NotEqual(CoverageResultCode.Success, (await f.Service.CreateAsync(owner.Id, new(owner.Id, inactive.Id, Start, End), default)).Code);
        var active = f.AddAccount();
        Assert.NotEqual(CoverageResultCode.Success, (await f.Service.CreateAsync(owner.Id, new(owner.Id, active.Id, End, Start), default)).Code);
        Assert.Empty(f.Coverages);
    }
    [Fact]
    public async Task DatesCanBeChangedAndThenRevocationIsFinal()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(owner.Id, new(owner.Id, delegated.Id, Start, End), default);
        var id = created.Value!.Id;
        var edited = await f.Service.UpdateDatesAsync(owner.Id, id, new(Start.AddDays(-2), End, created.Value.Version), default);
        Assert.Equal(CoverageResultCode.Success, edited.Code);
        Assert.Equal(Start, f.Changes.Last().PreviousStartDate);
        var revoked = await f.Service.RevokeAsync(owner.Id, id, new(edited.Value!.Version), default);
        Assert.Equal(CoverageResultCode.Success, revoked.Code);
        Assert.Equal("Revoked", revoked.Value!.TemporalStatus);
        var revocation = f.Changes.Last();
        Assert.Equal(Start.AddDays(-2), revocation.PreviousStartDate);
        Assert.Equal(End, revocation.PreviousEndDate);
        Assert.Equal(revocation.PreviousStartDate, revocation.NewStartDate);
        Assert.Equal(revocation.PreviousEndDate, revocation.NewEndDate);
        var rejected = await f.Service.UpdateDatesAsync(owner.Id, id, new(Start, End, revoked.Value.Version), default);
        Assert.Equal(CoverageResultCode.Conflict, rejected.Code);
        Assert.Equal(3, f.Changes.Count);
    }

    [Fact]
    public async Task OtherCoordinationCannotEditOrRevokeAndDenialIsAudited()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(owner.Id, new(owner.Id, delegated.Id, Start, End), default);
        var before = f.Changes.Count;
        var denied = await f.Service.RevokeAsync(delegated.Id, created.Value!.Id, new(created.Value.Version), default);
        Assert.Equal(CoverageResultCode.NotAuthorized, denied.Code);
        Assert.Equal(before, f.Changes.Count);
        Assert.Equal(SecurityEventOutcome.Denied, f.Events.Last().Outcome);
    }

    [Fact]
    public async Task MultipleOverlappingCoveragesAreRetained()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        Assert.Equal(CoverageResultCode.Success, (await f.Service.CreateAsync(owner.Id, new(owner.Id, delegated.Id, Start, End), default)).Code);
        Assert.Equal(CoverageResultCode.Success, (await f.Service.CreateAsync(owner.Id, new(owner.Id, delegated.Id, Start, End), default)).Code);
        Assert.Equal(2, f.Coverages.Count);
    }
    [Fact]
    public async Task StaleVersionDoesNotOverwriteOrAddHistory()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(owner.Id, new(null, delegated.Id, Start, End), default);
        var result = await f.Service.UpdateDatesAsync(owner.Id, created.Value!.Id, new(Start.AddDays(-1), End, "Ag=="), default);
        Assert.Equal(CoverageResultCode.Conflict, result.Code);
        Assert.Equal(Start, Assert.Single(f.Coverages).StartDate);
        Assert.Single(f.Changes);
    }

    [Fact]
    public async Task StaleVersionIsRejectedEvenWhenDatesMatchCurrentValues()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(owner.Id, new(null, delegated.Id, Start, End), default);

        var result = await f.Service.UpdateDatesAsync(owner.Id, created.Value!.Id, new(Start, End, "Ag=="), default);

        Assert.Equal(CoverageResultCode.Conflict, result.Code);
        Assert.Equal(0, f.ExpectedVersionChecks);
        Assert.Single(f.Changes);
        Assert.Single(f.Events);
    }

    [Fact]
    public async Task RoleChangeSuspendsAndRestorationReenablesWithinTheRange()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(owner.Id, new(null, delegated.Id, Start, End), default);
        delegated.Role = UserRole.SuperAdmin;
        Assert.True((await f.Service.GetAsync(owner.Id, created.Value!.Id, default)).Value!.Suspended);
        delegated.Role = UserRole.Coordination;
        Assert.False((await f.Service.GetAsync(owner.Id, created.Value.Id, default)).Value!.Suspended);
    }
}

using Hub.Business.Authorization;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Authorization;

public sealed class SuperAdminBusinessAuthorizationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ActiveSuperAdminCanEditAnyActiveBusiness(bool hasOwner)
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var admin = fixture.AddAccount(UserRole.SuperAdmin);
        var owner = hasOwner ? fixture.AddAccount(UserRole.Coordination) : null;

        var decision = await fixture.Service.AuthorizeAsync(new(admin.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner?.Id, new DateOnly(2026, 12, 22)), default);

        Assert.True(decision.Allowed);
        Assert.Equal(AuthorizationBasis.SuperAdmin, decision.AuthorizationBasis);
    }

    [Fact]
    public async Task SuperAdminCannotEditHistoricalBusiness()
    {
        var fixture = new CoordinationBusinessAuthorizationTestsFixture();
        var admin = fixture.AddAccount(UserRole.SuperAdmin);

        var decision = await fixture.Service.AuthorizeAsync(new(admin.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.VoluntaryWithdrawal, null, new DateOnly(2026, 12, 22)), default);

        Assert.False(decision.Allowed);
        Assert.Equal(AuthorizationReasonCode.HistoricalBusiness, decision.ReasonCode);
    }
}

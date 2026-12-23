using Hub.Business.Coverages;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class AdminCoverageTests
{
    [Fact]
    public async Task AdminCanManageAnyCoverageAndInspectHistory()
    {
        var f = new CoverageTestFixture();
        var admin = f.AddAccount(UserRole.SuperAdmin);
        var owner = f.AddAccount(status: UserAccountStatus.PendingReactivation);
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(admin.Id, new(owner.Id, delegated.Id, new(2026, 12, 20), new(2026, 12, 25)), default);
        Assert.Equal(CoverageResultCode.Success, created.Code);
        Assert.Equal(admin.Id, created.Value!.CreatedBy.Id);
        var list = await f.Service.ListAsync(admin.Id, CoverageView.All, 1, 50, default);
        Assert.Single(list.Value!.Items);
        var history = await f.Service.HistoryAsync(admin.Id, created.Value.Id, 1, 50, default);
        Assert.Equal(admin.Id, Assert.Single(history.Value!.Items).Actor.Id);
        var revoked = await f.Service.RevokeAsync(admin.Id, created.Value.Id, new(created.Value.Version), default);
        Assert.Equal(CoverageResultCode.Success, revoked.Code);
    }

    [Fact]
    public async Task CandidateListsApplyRolesAndDelegateState()
    {
        var f = new CoverageTestFixture();
        var admin = f.AddAccount(UserRole.SuperAdmin);
        var owner = f.AddAccount(status: UserAccountStatus.Deactivated);
        var active = f.AddAccount();
        var pending = f.AddAccount(status: UserAccountStatus.PendingInitialPassword);
        var owners = await f.Service.CandidatesAsync(admin.Id, CandidatePurpose.Owner, null, 1, 50, default);
        Assert.Contains(owners.Value!.Items, x => x.Id == owner.Id);
        Assert.Contains(owners.Value.Items, x => x.Id == pending.Id);
        var delegates = await f.Service.CandidatesAsync(admin.Id, CandidatePurpose.Delegate, owner.Id, 1, 50, default);
        Assert.Equal(active.Id, Assert.Single(delegates.Value!.Items).Id);
        Assert.Equal(CoverageResultCode.NotAuthorized, (await f.Service.CandidatesAsync(active.Id, CandidatePurpose.Owner, null, 1, 50, default)).Code);
    }
    [Fact]
    public async Task AdminStaleVersionIsRejectedAndHistoryRemainsUnchanged()
    {
        var f = new CoverageTestFixture();
        var admin = f.AddAccount(UserRole.SuperAdmin);
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var created = await f.Service.CreateAsync(admin.Id, new(owner.Id, delegated.Id, new(2026, 12, 20), new(2026, 12, 25)), default);
        var result = await f.Service.UpdateDatesAsync(admin.Id, created.Value!.Id, new(new(2026, 12, 19), new(2026, 12, 25), "Ag=="), default);
        Assert.Equal(CoverageResultCode.Conflict, result.Code);
        Assert.Single(f.Changes);
    }
}

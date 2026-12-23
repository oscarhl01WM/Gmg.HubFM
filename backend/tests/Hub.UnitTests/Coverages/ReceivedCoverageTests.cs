using Hub.Business.Coverages;
using Hub.Models.Enums;
using System.Text.Json;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class ReceivedCoverageTests
{
    [Fact]
    public async Task DelegateSeesOnlyReceivedCoveragesAndCannotInspectHistoryOrChangeThem()
    {
        var f = new CoverageTestFixture();
        var owner = f.AddAccount();
        var delegated = f.AddAccount();
        var other = f.AddAccount();
        var first = await f.Service.CreateAsync(owner.Id, new(null, delegated.Id, new(2026, 12, 20), new(2026, 12, 25)), default);
        await f.Service.CreateAsync(owner.Id, new(null, other.Id, new(2026, 12, 20), new(2026, 12, 25)), default);
        var result = await f.Service.ListAsync(delegated.Id, CoverageView.Received, 1, 50, default);
        Assert.Equal(1, result.Value!.TotalCount);
        var received = Assert.Single(result.Value.Items);
        Assert.Equal(first.Value!.Id, received.Id);
        Assert.Null(received.Version);
        var json = JsonSerializer.Serialize(received, JsonSerializerOptions.Web);
        Assert.DoesNotContain("\"version\"", json);
        Assert.Equal(CoverageResultCode.NotFound, (await f.Service.HistoryAsync(delegated.Id, received.Id, 1, 50, default)).Code);
        Assert.Equal(CoverageResultCode.NotAuthorized, (await f.Service.RevokeAsync(delegated.Id, received.Id, new("AQ=="), default)).Code);
        Assert.Contains(f.Events, e => e.Action == SecurityEventAction.BusinessReadDenied && e.Outcome == SecurityEventOutcome.Denied);
    }

    [Fact]
    public async Task CoordinatorCannotReadGlobalView()
    {
        var f = new CoverageTestFixture();
        var actor = f.AddAccount();
        Assert.Equal(CoverageResultCode.NotAuthorized, (await f.Service.ListAsync(actor.Id, CoverageView.All, 1, 50, default)).Code);
        Assert.Equal(SecurityEventOutcome.Denied, Assert.Single(f.Events).Outcome);
    }
}

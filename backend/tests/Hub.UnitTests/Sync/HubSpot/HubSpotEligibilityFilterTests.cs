using Hub.Business.Sync.HubSpot;
using Hub.Business.Sync;
using Xunit;

namespace Hub.UnitTests.Sync.HubSpot;

public sealed class HubSpotEligibilityFilterTests
{
    [Fact]
    public async Task MultipleActiveDeals_AreBothRejected_AndHistoricalDealRemainsEligible()
    {
        var deals = new DealCandidate[]
        {
            new("active-a", "Activo", ["contact"]), new("active-b", "Activo", ["contact"]),
            new("historic", "Egresado", ["contact"]), new("other", "Activo", ["other-contact"])
        };
        var result = await new HubSpotEligibilityFilter().ValidateAsync(deals, default);
        Assert.False(result["active-a"]);
        Assert.False(result["active-b"]);
        Assert.True(result["historic"]);
        Assert.True(result["other"]);
    }

    [Fact]
    public async Task MissingOrMultipleContacts_AndUnknownState_AreRejected()
    {
        var result = await new HubSpotEligibilityFilter().ValidateAsync(
            [new("none", "Activo", []), new("multiple", "Activo", ["a", "b"]),
             new("unknown", null, ["c"]), new("archived", "Activo", ["d"], true)], default);
        Assert.All(result.Values, value => Assert.False(value));
    }

    [Fact]
    public async Task ActiveDealWithAmbiguousAssociation_DoesNotHideConflict()
    {
        var result = await new HubSpotEligibilityFilter().ValidateAsync(
            [new("valid-contact", "Activo", ["a"]), new("multiple", "Activo", ["a", "b"])], default);
        Assert.False(result["valid-contact"]);
        Assert.False(result["multiple"]);
    }

    [Fact]
    public async Task UnknownState_PreventsConclusionsForSameContact()
    {
        var result = await new HubSpotEligibilityFilter().ValidateAsync(
            [new("active", "Activo", ["a"]), new("unknown", null, ["a"]),
                new("historical", "Egresado", ["a"]), new("unrelated", "Activo", ["b"])], default);
        Assert.False(result["active"]);
        Assert.False(result["unknown"]);
        Assert.True(result["historical"]);
        Assert.True(result["unrelated"]);
    }
}

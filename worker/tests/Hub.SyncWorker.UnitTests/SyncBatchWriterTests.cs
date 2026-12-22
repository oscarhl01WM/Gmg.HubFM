using System.Text.Json;
using Hub.SyncWorker.HubSpot;
using Hub.SyncWorker.Sync;
using Xunit;

namespace Hub.SyncWorker.UnitTests;

public sealed class SyncBatchWriterTests
{
    [Fact]
    public async Task IncompleteRead_DoesNotOutputPartialIdentities()
    {
        var writer = new SyncBatchWriter(new Reader(new([new("private-deal", "Activo", ["private-contact"])], false)), new HubSpotEligibilityFilter());
        var output = new StringWriter();
        Assert.Equal(2, await writer.WriteAsync(output, default));
        using var json = JsonDocument.Parse(output.ToString());
        Assert.False(json.RootElement.GetProperty("isComplete").GetBoolean());
        Assert.Empty(json.RootElement.GetProperty("items").EnumerateArray());
        Assert.DoesNotContain("private-deal", output.ToString());
    }

    [Fact]
    public async Task Conflicts_AreSentAsIneligibleWithoutContactIds()
    {
        var deals = new DealCandidate[] { new("a", "Activo", ["contact"]), new("b", "Activo", ["contact"]) };
        var writer = new SyncBatchWriter(new Reader(new(deals, true)), new HubSpotEligibilityFilter());
        var output = new StringWriter();
        Assert.Equal(0, await writer.WriteAsync(output, default));
        using var json = JsonDocument.Parse(output.ToString());
        Assert.All(json.RootElement.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.False(item.GetProperty("eligible").GetBoolean());
            Assert.Equal(JsonValueKind.Null, item.GetProperty("contactId").ValueKind);
        });
    }

    private sealed class Reader(HubSpotReadResult result) : IDealReader
    {
        public Task<HubSpotReadResult> ReadAsync(string executionId, CancellationToken cancellationToken) => Task.FromResult(result);
    }
}

using Hub.Business.Sync;
using Hub.Business.Sync.HubSpot;
using Xunit;

namespace Hub.UnitTests.Sync;

public sealed class SyncCandidateBatchTests
{
    [Fact]
    public async Task CompleteRead_UsesBusinessEligibilityBeforeReturningCandidates()
    {
        var reader = new Reader(new([new("a", "Activo", ["c"]), new("b", "Activo", ["c"]),
            new("history", "Egresado", ["c"])], true));
        var batch = await new SyncCandidateBatchReader(reader, new HubSpotEligibilityFilter()).ReadAsync(default);
        Assert.True(batch.IsComplete);
        Assert.All(batch.Items.Take(2), item => { Assert.False(item.Eligible); Assert.Null(item.ContactId); });
        Assert.True(batch.Items[2].Eligible);
        Assert.Equal("c", batch.Items[2].ContactId);
    }

    [Fact]
    public async Task IncompleteRead_ReturnsNoCandidates()
    {
        var reader = new Reader(new([new("a", "Activo", ["c"])], false));
        var batch = await new SyncCandidateBatchReader(reader, new HubSpotEligibilityFilter()).ReadAsync(default);
        Assert.False(batch.IsComplete);
        Assert.Empty(batch.Items);
    }

    [Fact]
    public async Task IncompleteDecisions_AreRejected()
    {
        var reader = new Reader(new([new("a", "Activo", ["c"])], true));
        await Assert.ThrowsAsync<InvalidOperationException>(() => new SyncCandidateBatchReader(reader, new IncompleteValidator()).ReadAsync(default));
    }

    private sealed class Reader(HubSpotReadResult result) : IDealReader
    {
        public Task<HubSpotReadResult> ReadAsync(string executionId, CancellationToken cancellationToken) => Task.FromResult(result);
    }

    private sealed class IncompleteValidator : ISyncCandidateValidator
    {
        public Task<IReadOnlyDictionary<string, bool>> ValidateAsync(IReadOnlyList<DealCandidate> deals, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, bool>>(new Dictionary<string, bool>());
    }
}

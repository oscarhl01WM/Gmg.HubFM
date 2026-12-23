using Hub.Business.Sync.HubSpot;
using Hub.Business.Sync;
using Xunit;

namespace Hub.UnitTests.Sync.HubSpot;

public sealed class HubSpotReaderTests
{
    [Fact]
    public async Task ReadsOnlyNonArchivedDealsAndAllContactPagesForMatchingPipeline()
    {
        var source = new FakeSource();
        source.Deals[(false, null)] = new([new("deal-a", "713763098", "Activo"),
            new("other", "another-pipeline", "Activo")], "next");
        source.Deals[(false, "next")] = new([new("deal-b", "713763098", "Egresado")], null);
        source.Deals[(true, null)] = new([new("archived-deal", "713763098", "Activo")], null);
        source.Contacts[("deal-a", null)] = new(["contact-a"], "next");
        source.Contacts[("deal-a", "next")] = new(["contact-a"], null);
        source.Contacts[("deal-b", null)] = new(["contact-b"], null);

        var result = await new HubSpotReader(source).ReadAsync("run", default);

        Assert.True(result.IsComplete);
        Assert.Equal(2, result.Deals.Count);
        Assert.Equal(new[] { "contact-a" }, result.Deals.Single(deal => deal.DealId == "deal-a").ContactIds);
        Assert.DoesNotContain(source.DealRequestKinds, archived => archived);
        Assert.DoesNotContain(result.Deals, deal => deal.DealId == "archived-deal");
        Assert.DoesNotContain(source.ContactRequests, request => request.DealId == "archived-deal");
        Assert.DoesNotContain(source.ContactRequests, request => request.DealId == "other");
    }

    [Fact]
    public async Task Reader_UsesTheSamePipelineAsTheSource()
    {
        var source = new FakeSource { PipelineId = "staging-pipeline" };
        source.Deals[(false, null)] = new([new("stage", "staging-pipeline", "Activo"),
            new("development", "713763098", "Activo")], null);
        source.Deals[(true, null)] = new([], null);
        source.Contacts[("stage", null)] = new(["contact"], null);

        var result = await new HubSpotReader(source).ReadAsync("run", default);

        Assert.True(result.IsComplete);
        Assert.Equal("stage", Assert.Single(result.Deals).DealId);
        Assert.DoesNotContain(source.ContactRequests, request => request.DealId == "development");
    }

    [Fact]
    public async Task FailedAssociationPage_ReturnsIncompleteAndDoesNotReturnPartialDeal()
    {
        var source = new FakeSource();
        source.Deals[(false, null)] = new([new("deal-a", "713763098", "Activo")], null);
        source.Contacts[("deal-a", null)] = new(["contact-a"], "missing");
        source.Deals[(true, null)] = new([], null);

        var result = await new HubSpotReader(source).ReadAsync("run", default);

        Assert.False(result.IsComplete);
        Assert.Empty(result.Deals);
    }

    [Fact]
    public async Task RepeatedCursor_MarksReadIncomplete()
    {
        var source = new FakeSource();
        source.Deals[(false, null)] = new([], "loop");
        source.Deals[(false, "loop")] = new([], "loop");

        var result = await new HubSpotReader(source).ReadAsync("run", default);

        Assert.False(result.IsComplete);
    }

    [Fact]
    public async Task MissingPipeline_CannotBeSilentlyDiscarded()
    {
        var source = new FakeSource();
        source.Deals[(false, null)] = new([new("deal-a", null, "Activo")], null);
        source.Deals[(true, null)] = new([], null);

        var result = await new HubSpotReader(source).ReadAsync("run", default);

        Assert.False(result.IsComplete);
        Assert.Empty(result.Deals);
    }

    [Fact]
    public async Task AssociationFailure_IdentifiesStageWithoutExposingIds()
    {
        var source = new FakeSource();
        source.Deals[(false, null)] = new([new("deal-private", "713763098", "Activo")], null);

        var result = await new HubSpotReader(source).ReadAsync("run", default);

        Assert.False(result.IsComplete);
        Assert.Equal(HubSpotReadStage.Associations, result.FailureStage);
        Assert.False(result.FailureArchived);
        Assert.Empty(result.Deals);
    }

    [Fact]
    public async Task Cancellation_IsNotReportedAsSuccess()
    {
        var source = new FakeSource();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new HubSpotReader(source).ReadAsync("run", cancellation.Token));
    }

    [Fact]
    public async Task TransientFailures_AreRetriedWithRequestedDelay()
    {
        var source = new FakeSource { TransientFailuresRemaining = 2 };
        source.Deals[(false, null)] = new([], null);
        source.Deals[(true, null)] = new([], null);
        var delays = new List<TimeSpan>();
        var sink = new AttemptSink();
        var reader = new HubSpotReader(source, (delay, _) => { delays.Add(delay); return Task.CompletedTask; },
            new SyncAttemptLogger(sink));

        var result = await reader.ReadAsync("run", default);

        Assert.True(result.IsComplete);
        Assert.Equal(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1) }, delays);
        Assert.Equal(new[] { 1, 2 }, sink.Events.Select(entry => entry.Attempt));
        Assert.All(sink.Events, entry => Assert.Equal(SyncAttemptResult.Retrying, entry.Result));
    }

    [Fact]
    public async Task ExhaustedRetries_ReturnIncomplete()
    {
        var source = new FakeSource { TransientFailuresRemaining = 5 };
        var sink = new AttemptSink();
        var reader = new HubSpotReader(source, (_, _) => Task.CompletedTask, new SyncAttemptLogger(sink));

        var result = await reader.ReadAsync("run", default);

        Assert.False(result.IsComplete);
        Assert.Equal(3, source.DealRequests);
        Assert.Equal(SyncAttemptResult.Failed, sink.Events.Last().Result);
        Assert.Equal(3, sink.Events.Last().Attempt);
    }

    private sealed class AttemptSink : ISyncAttemptSink
    {
        public List<SyncAttemptEvent> Events { get; } = [];
        public void Write(SyncAttemptEvent entry) => Events.Add(entry);
    }

    private sealed class FakeSource : IHubSpotSource
    {
        public string PipelineId { get; init; } = "713763098";
        public Dictionary<(bool Archived, string? Cursor), Page<DealRecord>> Deals { get; } = new();
        public Dictionary<(string DealId, string? Cursor), Page<string>> Contacts { get; } = new();
        public List<(string DealId, string? Cursor)> ContactRequests { get; } = [];
        public int TransientFailuresRemaining { get; set; }
        public int DealRequests { get; private set; }
        public List<bool> DealRequestKinds { get; } = [];

        public Task<Page<DealRecord>> ReadDealsAsync(bool archived, string? cursor, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            DealRequests++;
            DealRequestKinds.Add(archived);
            if (TransientFailuresRemaining-- > 0) throw new HubSpotTransientException(TimeSpan.FromSeconds(1));
            return Task.FromResult(Deals[(archived, cursor)]);
        }

        public Task<Page<string>> ReadContactIdsAsync(string dealId, string? cursor, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ContactRequests.Add((dealId, cursor));
            return Task.FromResult(Contacts[(dealId, cursor)]);
        }
    }
}

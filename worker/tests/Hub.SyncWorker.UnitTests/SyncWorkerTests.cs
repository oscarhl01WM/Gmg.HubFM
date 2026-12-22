using Hub.SyncWorker.HubSpot;
using Hub.SyncWorker.Sync;
using SyncRunner = Hub.SyncWorker.Sync.SyncWorker;
using Xunit;

namespace Hub.SyncWorker.UnitTests;

public sealed class SyncWorkerTests
{
    [Fact]
    public async Task CompleteRead_ReportsExclusiveCounts()
    {
        var dependencies = new Dependencies
        {
            ReadResult = new([Deal("a"), Deal("b"), Deal("c"), Deal("d")], true),
            Results = { ["a"] = SyncOutcome.Created, ["b"] = SyncOutcome.ContactUpdated,
                ["c"] = SyncOutcome.Unchanged, ["d"] = SyncOutcome.Failed }
        };

        var result = await new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", default);

        Assert.Equal(new SyncSummary(SyncResultStatus.Partial, 1, 1, 1, 1), result);
        Assert.Equal(4, dependencies.ValidatedCount);
        Assert.Equal(result, dependencies.Report);
    }

    [Fact]
    public async Task IncompleteRead_DoesNotValidateOrSendCandidates()
    {
        var dependencies = new Dependencies { ReadResult = new([Deal("a")], false) };

        var result = await new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", default);

        Assert.Equal(new SyncSummary(SyncResultStatus.Failed, 0, 0, 0, 0), result);
        Assert.Equal(0, dependencies.ValidatedCount);
        Assert.Empty(dependencies.Sent);
    }

    [Fact]
    public async Task ActiveConflicts_BothCountAsFailed_WhileOtherDealsAreProcessed()
    {
        var dependencies = new Dependencies
        {
            ReadResult = new([new("active-a", "Activo", ["contact"]),
                new("active-b", "Activo", ["contact"]), new("historic", "Egresado", ["contact"])], true),
            Results = { ["historic"] = SyncOutcome.Created }
        };
        var result = await new SyncRunner(dependencies, new HubSpotEligibilityFilter(), dependencies).RunAsync("run", default);
        Assert.Equal(new SyncSummary(SyncResultStatus.Partial, 1, 0, 0, 2), result);
        Assert.Equal(["historic"], dependencies.Sent);
    }

    [Fact]
    public async Task AllUnchanged_IsComplete()
    {
        var dependencies = new Dependencies { ReadResult = new([Deal("a")], true),
            Results = { ["a"] = SyncOutcome.Unchanged } };

        var result = await new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", default);

        Assert.Equal(SyncResultStatus.Completed, result.Status);
        Assert.Equal(1, result.Unchanged);
    }

    [Fact]
    public async Task RejectedCandidate_IsCountedAsFailedWithoutSending()
    {
        var dependencies = new Dependencies { ReadResult = new([Deal("a")], true), Reject = true };

        var result = await new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", default);

        Assert.Equal(SyncResultStatus.Failed, result.Status);
        Assert.Equal(1, result.Failed);
        Assert.Empty(dependencies.Sent);
    }

    [Fact]
    public async Task IncompleteValidation_DoesNotSendAnyCandidates()
    {
        var dependencies = new Dependencies { ReadResult = new([Deal("a"), Deal("b")], true), OmitDecision = true };

        var result = await new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", default);

        Assert.Equal(SyncResultStatus.Failed, result.Status);
        Assert.Equal(0, result.Failed);
        Assert.Empty(dependencies.Sent);
    }

    [Fact]
    public async Task UnexpectedReadFailure_ReportsFailedWithoutExposingError()
    {
        var dependencies = new Dependencies { FailRead = true };

        var result = await new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", default);

        Assert.Equal(new SyncSummary(SyncResultStatus.Failed, 0, 0, 0, 0), result);
        Assert.Equal(result, dependencies.Report);
    }

    [Fact]
    public async Task CandidateApplyFailure_IsNotRetriedAndIsCountedFailed()
    {
        var dependencies = new Dependencies { ReadResult = new([Deal("a")], true), FailApply = true };

        var result = await new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", default);

        Assert.Equal(SyncResultStatus.Failed, result.Status);
        Assert.Equal(1, result.Failed);
        Assert.Single(dependencies.Sent);
    }

    [Fact]
    public async Task CancelledRun_DoesNotReportCompleted()
    {
        var dependencies = new Dependencies();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new SyncRunner(dependencies, dependencies, dependencies).RunAsync("run", cancellation.Token));
        Assert.Null(dependencies.Report);
    }

    private static DealCandidate Deal(string id) => new(id, "Activo", ["contact"]);

    private sealed class Dependencies : IDealReader, ISyncCandidateValidator, ISyncHubClient
    {
        public HubSpotReadResult ReadResult { get; init; } = new([], true);
        public Dictionary<string, SyncOutcome> Results { get; } = new();
        public List<string> Sent { get; } = [];
        public bool Reject { get; init; }
        public bool OmitDecision { get; init; }
        public bool FailRead { get; init; }
        public bool FailApply { get; init; }
        public int ValidatedCount { get; private set; }
        public SyncSummary? Report { get; private set; }

        public Task<HubSpotReadResult> ReadAsync(string executionId, CancellationToken cancellationToken)
        {
            if (FailRead) throw new InvalidOperationException("Detalle interno simulado");
            return Task.FromResult(ReadResult);
        }

        public Task<IReadOnlyDictionary<string, bool>> ValidateAsync(IReadOnlyList<DealCandidate> deals,
            CancellationToken cancellationToken)
        {
            ValidatedCount = deals.Count;
            return Task.FromResult<IReadOnlyDictionary<string, bool>>(
                deals.Skip(OmitDecision ? 1 : 0).ToDictionary(deal => deal.DealId, _ => !Reject, StringComparer.Ordinal));
        }

        public Task<SyncOutcome> ApplyAsync(string executionId, DealCandidate deal, CancellationToken cancellationToken)
        {
            Sent.Add(deal.DealId);
            if (FailApply) throw new InvalidOperationException("Detalle interno simulado");
            return Task.FromResult(Results[deal.DealId]);
        }

        public Task ReportAsync(string executionId, SyncSummary summary, CancellationToken cancellationToken)
        {
            Report = summary;
            return Task.CompletedTask;
        }
    }
}

using Hub.Api.Students;
using Hub.Business.Sync;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class LocalStudentSyncProcessorTests
{
    [Fact]
    public async Task CompleteRead_ProcessesAllCandidatesAndCompletes()
    {
        var store = new Store();
        await new LocalStudentSyncProcessor(new Source(new(true, [new("a", "c", true), new("b", null, false)])), store).RunAsync(default);
        Assert.Equal(["a", "b"], store.Processed);
        Assert.True(store.Completed);
        Assert.False(store.Failed);
    }

    [Fact]
    public async Task IncompleteRead_DoesNotProcessAnyCandidate()
    {
        var store = new Store();
        await new LocalStudentSyncProcessor(new Source(new(false, [new("a", "c", true)])), store).RunAsync(default);
        Assert.Empty(store.Processed);
        Assert.True(store.Failed);
        Assert.False(store.Completed);
    }

    [Fact]
    public async Task Revocation_StopsBeforeTheNextCandidate()
    {
        var store = new Store { RevokeAfter = 1 };
        await new LocalStudentSyncProcessor(new Source(new(true, [new("a", "c", true), new("b", "d", true)])), store).RunAsync(default);
        Assert.Equal(["a"], store.Processed);
        Assert.True(store.Failed);
        Assert.False(store.Completed);
    }

    [Fact]
    public async Task SourceFailure_ReportsFailureWithoutProcessing()
    {
        var store = new Store();
        await new LocalStudentSyncProcessor(new FailingSource(), store).RunAsync(default);
        Assert.Empty(store.Processed);
        Assert.True(store.Failed);
        Assert.False(store.Completed);
    }

    private sealed class Source(LocalSyncBatch batch) : ILocalSyncBatchProcess
    {
        public bool IsAvailable => true;
        public Task<LocalSyncBatch> ReadAsync(CancellationToken cancellationToken) => Task.FromResult(batch);
    }

    private sealed class FailingSource : ILocalSyncBatchProcess
    {
        public bool IsAvailable => true;
        public Task<LocalSyncBatch> ReadAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("Detalle interno");
    }

    private sealed class Store : ILocalStudentSyncStore
    {
        public List<string> Processed { get; } = [];
        public int RevokeAfter { get; init; } = int.MaxValue;
        public bool Completed { get; private set; }
        public bool Failed { get; private set; }

        public Task<bool> ProcessAsync(LocalSyncItem item, CancellationToken cancellationToken)
        {
            if (Processed.Count >= RevokeAfter) return Task.FromResult(false);
            Processed.Add(item.DealId);
            return Task.FromResult(true);
        }
        public Task CompleteAsync(CancellationToken cancellationToken) { Completed = true; return Task.CompletedTask; }
        public Task FailAsync(CancellationToken cancellationToken) { Failed = true; return Task.CompletedTask; }
    }
}

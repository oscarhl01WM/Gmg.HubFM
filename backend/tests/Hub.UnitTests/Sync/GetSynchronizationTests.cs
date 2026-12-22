using Hub.Business.Sync;
using Xunit;

namespace Hub.UnitTests.Sync;

public sealed class GetSynchronizationTests
{
    [Fact]
    public async Task AuthorizedActor_ReceivesStatusAndCounts()
    {
        var execution = new SyncExecution();
        execution.Start();
        execution.Finish(false, new SyncCounts(1, 2, 3, 1));
        var dependency = new Dependencies { Allowed = true, Execution = execution };

        var result = await new GetSynchronizationService(dependency, dependency).GetAsync("actor", "id", default);

        Assert.Null(result.Error);
        Assert.Equal(SyncExecutionStatus.Partial, result.Status);
        Assert.Equal(new SyncCounts(1, 2, 3, 1), result.Counts);
    }

    [Fact]
    public async Task UnauthorizedActor_DoesNotReadExecution()
    {
        var dependency = new Dependencies { Allowed = false };
        var result = await new GetSynchronizationService(dependency, dependency).GetAsync("actor", "id", default);

        Assert.Equal(SyncRequestError.Forbidden, result.Error);
        Assert.Equal(0, dependency.Reads);
    }

    [Fact]
    public async Task MissingExecution_ReturnsNotFound()
    {
        var dependency = new Dependencies { Allowed = true };
        var result = await new GetSynchronizationService(dependency, dependency).GetAsync("actor", "id", default);

        Assert.Equal(SyncRequestError.NotFound, result.Error);
    }

    [Fact]
    public async Task StoreFailure_ReturnsSanitizedUnavailable()
    {
        var dependency = new Dependencies { Allowed = true, Fail = true };
        var result = await new GetSynchronizationService(dependency, dependency).GetAsync("actor", "id", default);

        Assert.Equal(SyncRequestError.Unavailable, result.Error);
        Assert.Null(result.Counts);
    }

    private sealed class Dependencies : ISyncAuthorization, ISyncExecutionStore
    {
        public bool Allowed { get; init; }
        public bool Fail { get; init; }
        public SyncExecution? Execution { get; init; }
        public int Reads { get; private set; }

        public Task<bool> CanManageAsync(string actorId, CancellationToken cancellationToken) => Task.FromResult(Allowed);

        public Task<SyncExecution?> FindAsync(string executionId, CancellationToken cancellationToken)
        {
            Reads++;
            if (Fail) throw new InvalidOperationException("Detalle interno simulado");
            return Task.FromResult(Execution);
        }
    }
}

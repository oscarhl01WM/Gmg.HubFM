using Hub.Business.Sync;
using Xunit;

namespace Hub.UnitTests.Sync;

public sealed class StartSynchronizationTests
{
    [Fact]
    public async Task AuthorizedActor_StartsReservedExecution()
    {
        var dependencies = new Dependencies { Allowed = true, ExecutionId = "execution-a" };
        var service = new StartSynchronizationService(dependencies, dependencies, dependencies);

        var result = await service.StartAsync("actor", default);

        Assert.Equal("execution-a", result.ExecutionId);
        Assert.Equal(SyncExecutionStatus.Pending, result.Status);
        Assert.Null(result.Error);
        Assert.Equal("execution-a", dependencies.LaunchedId);
    }

    [Fact]
    public async Task UnauthorizedActor_DoesNotReserveOrStart()
    {
        var dependencies = new Dependencies { Allowed = false };
        var service = new StartSynchronizationService(dependencies, dependencies, dependencies);

        var result = await service.StartAsync("actor", default);

        Assert.Equal(SyncRequestError.Forbidden, result.Error);
        Assert.Equal(0, dependencies.ReserveCalls);
        Assert.Null(dependencies.LaunchedId);
    }

    [Fact]
    public async Task AlreadyRunning_DoesNotLaunchAnotherExecution()
    {
        var dependencies = new Dependencies { Allowed = true, ExecutionId = null };
        var service = new StartSynchronizationService(dependencies, dependencies, dependencies);

        var result = await service.StartAsync("actor", default);

        Assert.Equal(SyncRequestError.AlreadyRunning, result.Error);
        Assert.Null(dependencies.LaunchedId);
    }

    [Fact]
    public async Task LaunchFailure_ReturnsSanitizedUnavailable()
    {
        var dependencies = new Dependencies { Allowed = true, ExecutionId = "execution-a", FailLaunch = true };
        var service = new StartSynchronizationService(dependencies, dependencies, dependencies);

        var result = await service.StartAsync("actor", default);

        Assert.Equal(SyncRequestError.Unavailable, result.Error);
        Assert.Null(result.ExecutionId);
        Assert.Null(result.Status);
    }

    [Fact]
    public async Task Cancellation_IsPropagated()
    {
        var dependencies = new Dependencies { Allowed = true, ExecutionId = "execution-a", CancelLaunch = true };
        var service = new StartSynchronizationService(dependencies, dependencies, dependencies);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => service.StartAsync("actor", cancellation.Token));
    }

    private sealed class Dependencies : ISyncAuthorization, ISyncExecutionCoordinator, ISyncExecutionLauncher
    {
        public bool Allowed { get; init; }
        public string? ExecutionId { get; init; }
        public bool FailLaunch { get; init; }
        public bool CancelLaunch { get; init; }
        public int ReserveCalls { get; private set; }
        public string? LaunchedId { get; private set; }

        public Task<bool> CanManageAsync(string actorId, CancellationToken cancellationToken) => Task.FromResult(Allowed);

        public Task<string?> TryBeginAsync(CancellationToken cancellationToken)
        {
            ReserveCalls++;
            return Task.FromResult(ExecutionId);
        }

        public Task LaunchAsync(string executionId, CancellationToken cancellationToken)
        {
            if (CancelLaunch) throw new OperationCanceledException(cancellationToken);
            if (FailLaunch) throw new InvalidOperationException("Detalle interno simulado");
            LaunchedId = executionId;
            return Task.CompletedTask;
        }
    }
}

using Hub.Api.Development;
using Xunit;

namespace Hub.UnitTests.Development;

public sealed class LocalPreviewRunnerTests
{
    [Fact]
    public async Task ConcurrentRequest_IsRejectedUntilFirstCompletes()
    {
        var process = new PendingProcess();
        var runner = new LocalPreviewRunner(process);
        var first = runner.TryRunAsync(default);

        Assert.Null(await runner.TryRunAsync(default));
        process.Completion.SetResult(Sample());
        Assert.NotNull(await first);
        Assert.NotNull(await runner.TryRunAsync(default));
    }

    [Fact]
    public async Task FailedProcess_DoesNotLeaveLockHeld()
    {
        var runner = new LocalPreviewRunner(new FailingProcess());
        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.TryRunAsync(default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => runner.TryRunAsync(default));
    }

    private static LocalPreviewReport Sample() => new(true, "Development", "default", 0, 0, 0, 0, 0, 0, 0, 0, 0, null, null, null);

    private sealed class PendingProcess : ILocalPreviewProcess
    {
        public TaskCompletionSource<LocalPreviewReport> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Task<LocalPreviewReport> RunAsync(CancellationToken cancellationToken) => Completion.Task;
    }

    private sealed class FailingProcess : ILocalPreviewProcess
    {
        public Task<LocalPreviewReport> RunAsync(CancellationToken cancellationToken) => throw new InvalidOperationException();
    }
}

using Hub.Business.Sync;
using Xunit;

namespace Hub.UnitTests.Sync;

public sealed class SyncExecutionTests
{
    [Fact]
    public void NewExecution_IsPendingWithZeroCounts()
    {
        var execution = new SyncExecution();
        Assert.Equal(SyncExecutionStatus.Pending, execution.Status);
        Assert.Equal(new SyncCounts(0, 0, 0, 0), execution.Counts);
    }

    [Theory]
    [InlineData(true, 0, 0, 0, 0, SyncExecutionStatus.Completed)]
    [InlineData(true, 0, 0, 2, 0, SyncExecutionStatus.Completed)]
    [InlineData(true, 1, 1, 1, 1, SyncExecutionStatus.Partial)]
    [InlineData(false, 1, 0, 0, 0, SyncExecutionStatus.Partial)]
    [InlineData(false, 0, 0, 0, 0, SyncExecutionStatus.Failed)]
    [InlineData(true, 0, 0, 0, 1, SyncExecutionStatus.Failed)]
    public void Finish_ClassifiesCompleteAndIncompleteReads(bool complete, int created, int updated,
        int unchanged, int failed, SyncExecutionStatus expected)
    {
        var execution = new SyncExecution();
        execution.Start();
        execution.Finish(complete, new SyncCounts(created, updated, unchanged, failed));

        Assert.Equal(expected, execution.Status);
        Assert.Equal(new SyncCounts(created, updated, unchanged, failed), execution.Counts);
    }

    [Fact]
    public void Finish_RequiresRunningExecution()
    {
        var execution = new SyncExecution();
        Assert.Throws<InvalidOperationException>(() => execution.Finish(true, new SyncCounts(0, 0, 0, 0)));
    }

    [Fact]
    public void Start_CannotStartRunningExecutionAgain()
    {
        var execution = new SyncExecution();
        execution.Start();
        Assert.Throws<InvalidOperationException>(() => execution.Start());
    }

    [Fact]
    public void Finish_RejectsMissingCountsWithoutChangingState()
    {
        var execution = new SyncExecution();
        execution.Start();
        Assert.Throws<ArgumentNullException>(() => execution.Finish(true, null!));
        Assert.Equal(SyncExecutionStatus.Running, execution.Status);
    }

    [Fact]
    public void TerminalExecution_CannotBeChangedOrRestarted()
    {
        var execution = new SyncExecution();
        execution.Start();
        execution.Finish(true, new SyncCounts(1, 0, 0, 0));

        Assert.Throws<InvalidOperationException>(() => execution.Start());
        Assert.Throws<InvalidOperationException>(() => execution.Finish(false, new SyncCounts(0, 0, 0, 1)));
        Assert.Equal(new SyncCounts(1, 0, 0, 0), execution.Counts);
    }

    [Theory]
    [InlineData(-1, 0, 0, 0)]
    [InlineData(0, -1, 0, 0)]
    [InlineData(0, 0, -1, 0)]
    [InlineData(0, 0, 0, -1)]
    public void Counts_RejectNegativeValues(int created, int updated, int unchanged, int failed)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SyncCounts(created, updated, unchanged, failed));
    }
}

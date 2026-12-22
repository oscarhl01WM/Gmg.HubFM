using Hub.Models.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentSyncRunTests
{
    [Fact]
    public void CompletedRun_StoresExclusiveCounts()
    {
        var now = DateTimeOffset.UtcNow;
        var run = new StudentSyncRun(Guid.NewGuid(), Guid.NewGuid(), now);
        run.Start();
        run.CountCreated();
        run.CountContactUpdated();
        run.CountUnchanged();
        run.Finish(true, now);
        Assert.Equal(StudentSyncRunStatus.Completed, run.Status);
        Assert.Equal((1, 1, 1, 0), (run.Created, run.ContactUpdated, run.Unchanged, run.Failed));
        Assert.Throws<InvalidOperationException>(() => run.CountFailed());
    }

    [Fact]
    public void RevocationAfterSuccess_IsPartialAndRetainsCounts()
    {
        var run = new StudentSyncRun(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        run.Start();
        run.CountCreated();
        run.Finish(false, DateTimeOffset.UtcNow);
        Assert.Equal(StudentSyncRunStatus.Partial, run.Status);
        Assert.Equal(1, run.Created);
    }

    [Fact]
    public void IncompleteReadBeforeWrites_IsFailedWithNoCounts()
    {
        var run = new StudentSyncRun(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        run.Start();
        run.Finish(false, DateTimeOffset.UtcNow);
        Assert.Equal(StudentSyncRunStatus.Failed, run.Status);
        Assert.Equal((0, 0, 0, 0), (run.Created, run.ContactUpdated, run.Unchanged, run.Failed));
    }
}

using Hub.Business.Sync;
using Xunit;

namespace Hub.UnitTests.Sync.HubSpot;

public sealed class SyncAttemptLoggerTests
{
    [Fact]
    public void RecordsOnlyStructuredAllowedFields()
    {
        var sink = new Sink();
        var logger = new SyncAttemptLogger(sink);

        logger.Record("run", 2, SyncAttemptResult.Retrying, SyncAttemptError.TransientSource);

        Assert.Equal(new SyncAttemptEvent("run", 2, SyncAttemptResult.Retrying, SyncAttemptError.TransientSource), sink.Event);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("run\ninjected")]
    public void InvalidExecutionId_IsNotWritten(string executionId)
    {
        var sink = new Sink();
        var logger = new SyncAttemptLogger(sink);

        Assert.ThrowsAny<ArgumentException>(() => logger.Record(executionId, 1, SyncAttemptResult.Failed, SyncAttemptError.Source));
        Assert.Null(sink.Event);
    }

    [Fact]
    public void InvalidAttemptOrCode_IsNotWritten()
    {
        var sink = new Sink();
        var logger = new SyncAttemptLogger(sink);

        Assert.Throws<ArgumentOutOfRangeException>(() => logger.Record("run", 0, SyncAttemptResult.Failed, SyncAttemptError.Source));
        Assert.Throws<ArgumentOutOfRangeException>(() => logger.Record("run", 1, (SyncAttemptResult)99, SyncAttemptError.Source));
        Assert.Throws<ArgumentOutOfRangeException>(() => logger.Record("run", 1, SyncAttemptResult.Failed, (SyncAttemptError)99));
        Assert.Null(sink.Event);
    }

    private sealed class Sink : ISyncAttemptSink
    {
        public SyncAttemptEvent? Event { get; private set; }
        public void Write(SyncAttemptEvent entry) => Event = entry;
    }
}

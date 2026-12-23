using Xunit;

namespace Hub.SyncWorker.UnitTests;

public sealed class ProgramTests
{
    [Fact]
    public void ScheduledTrigger_IsNotEnabled() => Assert.NotEqual(0, Program.Main([]));
}

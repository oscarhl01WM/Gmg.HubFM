using Hub.SyncWorker;
using Xunit;

namespace Hub.SyncWorker.UnitTests;

public sealed class WorkerSettingsTests
{
    public static string? Value(string name) => name switch
    {
        "HUB_WORKER_API_URL" => "https://hub.test:5001",
        "HUB_WORKER_ORIGIN" => "https://frontend.test",
        "HUB_WORKER_EMAIL" => "worker@example.test",
        "HUB_WORKER_PASSWORD" => "synthetic-password",
        _ => null
    };

    [Fact]
    public void ValidConfiguration_IsAccepted()
    {
        Assert.True(WorkerSettings.TryRead(Value, out var settings));
        Assert.Equal("https://hub.test:5001/", settings!.ApiUrl.ToString());
    }

    [Theory]
    [InlineData("HUB_WORKER_API_URL", "http://hub.test")]
    [InlineData("HUB_WORKER_API_URL", "https://user:password@hub.test")]
    [InlineData("HUB_WORKER_API_URL", "https://hub.test/path")]
    [InlineData("HUB_WORKER_ORIGIN", "https://frontend.test/path")]
    [InlineData("HUB_WORKER_ORIGIN", "https://frontend.test/")]
    [InlineData("HUB_WORKER_EMAIL", "")]
    [InlineData("HUB_WORKER_PASSWORD", "")]
    public void InvalidConfiguration_IsRejected(string name, string invalid)
    {
        Assert.False(WorkerSettings.TryRead(key => key == name ? invalid : Value(key), out var settings));
        Assert.Null(settings);
    }
}

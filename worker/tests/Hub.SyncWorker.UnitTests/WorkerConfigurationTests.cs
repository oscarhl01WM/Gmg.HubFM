using Hub.SyncWorker.Preview;
using Xunit;

namespace Hub.SyncWorker.UnitTests;

public sealed class WorkerConfigurationTests
{
    [Theory]
    [InlineData("Development", "default")]
    [InlineData("Staging", "default")]
    [InlineData("Production", "713763098")]
    public void PackagedConfiguration_UsesConfirmedPipelineForEachEnvironment(string environment, string expected)
    {
        Assert.Equal(expected, WorkerConfiguration.ReadPipelineId(AppContext.BaseDirectory, environment));
    }

    [Fact]
    public void Pipeline_UsesEnvironmentSpecificFile()
    {
        using var files = new ConfigurationFiles();
        files.Write("appsettings.json", """{"HubSpot":{"PipelineId":""}}""");
        files.Write("appsettings.Development.json", """{"HubSpot":{"PipelineId":"development-id"}}""");
        files.Write("appsettings.Staging.json", """{"HubSpot":{"PipelineId":"staging-id"}}""");

        Assert.Equal("development-id", WorkerConfiguration.ReadPipelineId(files.Path, null));
        Assert.Equal("staging-id", WorkerConfiguration.ReadPipelineId(files.Path, "Staging"));
    }

    [Fact]
    public void UnconfiguredProduction_DoesNotFallBackToDevelopmentId()
    {
        using var files = new ConfigurationFiles();
        files.Write("appsettings.json", """{"HubSpot":{"PipelineId":""}}""");
        files.Write("appsettings.Development.json", """{"HubSpot":{"PipelineId":"development-id"}}""");

        Assert.Equal("", WorkerConfiguration.ReadPipelineId(files.Path, "Production"));
    }

    [Theory]
    [InlineData("../Production")]
    [InlineData("Staging/elsewhere")]
    [InlineData(" Staging")]
    public void InvalidEnvironment_IsRejected(string environment)
    {
        using var files = new ConfigurationFiles();
        Assert.Throws<ArgumentException>(() => WorkerConfiguration.ReadPipelineId(files.Path, environment));
    }

    private sealed class ConfigurationFiles : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"hub-worker-config-{Guid.NewGuid():N}");

        public ConfigurationFiles() => Directory.CreateDirectory(Path);
        public void Write(string fileName, string content) => File.WriteAllText(System.IO.Path.Combine(Path, fileName), content);
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}

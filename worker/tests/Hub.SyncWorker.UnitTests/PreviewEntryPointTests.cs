using Hub.SyncWorker.Preview;
using Xunit;

namespace Hub.SyncWorker.UnitTests;

public sealed class PreviewEntryPointTests
{
    [Fact]
    public async Task WrongArguments_DoNotLoadSecretOrStart()
    {
        var loaded = false;
        var started = false;
        var error = new StringWriter();

        var exitCode = await PreviewEntryPoint.RunAsync([], () => "test-pipeline", () => { loaded = true; return "test-token"; },
            (_, _, _) => { started = true; return Task.FromResult(0); }, error);

        Assert.Equal(2, exitCode);
        Assert.False(loaded);
        Assert.False(started);
        Assert.Contains("--preview", error.ToString());
    }

    [Fact]
    public async Task MissingSecret_DoesNotStart()
    {
        var started = false;
        var error = new StringWriter();

        var exitCode = await PreviewEntryPoint.RunAsync(["--preview"], () => "test-pipeline", () => null,
            (_, _, _) => { started = true; return Task.FromResult(0); }, error);

        Assert.Equal(2, exitCode);
        Assert.False(started);
        Assert.Contains("User Secrets", error.ToString());
    }

    [Fact]
    public async Task Exception_IsSanitizedWithoutPrintingCredential()
    {
        var error = new StringWriter();

        var exitCode = await PreviewEntryPoint.RunAsync(["--preview"], () => "test-pipeline", () => "test-token",
            (_, _, _) => throw new InvalidOperationException("test-token private details"), error);

        Assert.Equal(2, exitCode);
        Assert.DoesNotContain("test-token", error.ToString());
        Assert.DoesNotContain("private details", error.ToString());
    }

    [Fact]
    public async Task Preview_UsesSecretAndReturnsResult()
    {
        string? received = null;
        var exitCode = await PreviewEntryPoint.RunAsync(["--preview"], () => "test-pipeline", () => "test-token", (key, pipeline, json) =>
        {
            received = key;
            Assert.Equal("test-pipeline", pipeline);
            Assert.False(json);
            return Task.FromResult(2);
        }, new StringWriter());

        Assert.Equal(2, exitCode);
        Assert.Equal("test-token", received);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" pipeline")]
    [InlineData("pipeline\n")]
    public async Task InvalidPipeline_DoesNotLoadSecretOrStart(string? pipeline)
    {
        var loaded = false;
        var started = false;
        var error = new StringWriter();

        var exitCode = await PreviewEntryPoint.RunAsync(["--preview"], () => pipeline,
            () => { loaded = true; return "test-token"; },
            (_, _, _) => { started = true; return Task.FromResult(0); }, error);

        Assert.Equal(2, exitCode);
        Assert.False(loaded);
        Assert.False(started);
        Assert.Contains("HubSpot:PipelineId", error.ToString());
    }

    [Fact]
    public async Task JsonPreview_RequestsStructuredOutput()
    {
        var requested = false;
        var exitCode = await PreviewEntryPoint.RunAsync(["--preview-json"], () => "test-pipeline", () => "test-token",
            (_, _, json) => { requested = json; return Task.FromResult(0); }, new StringWriter());
        Assert.Equal(0, exitCode);
        Assert.True(requested);
    }

    [Fact]
    public async Task SyncMode_InvokesOnlyTheSyncCallback()
    {
        var previewCalled = false;
        var syncCalled = false;
        var exitCode = await PreviewEntryPoint.RunAsync(["--sync-json"], () => "pipeline", () => "test-token",
            (_, _, _) => { previewCalled = true; return Task.FromResult(0); }, new StringWriter(),
            (key, pipeline) => { syncCalled = key == "test-token" && pipeline == "pipeline"; return Task.FromResult(0); });
        Assert.Equal(0, exitCode);
        Assert.True(syncCalled);
        Assert.False(previewCalled);
    }
}

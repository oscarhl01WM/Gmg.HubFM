using Hub.Api.Development;
using Xunit;

namespace Hub.UnitTests.Development;

public sealed class LocalWorkerPreviewProcessTests
{
    [Fact]
    public void Invocation_UsesFixedWorkerAndDevelopmentWithoutShellOrCredentials()
    {
        var start = LocalWorkerPreviewProcess.CreateStartInfo("/workspace/backend/src/Hub.Api");

        Assert.False(start.UseShellExecute);
        Assert.True(start.RedirectStandardOutput);
        Assert.True(start.RedirectStandardError);
        Assert.Equal("Development", start.Environment["DOTNET_ENVIRONMENT"]);
        Assert.Equal("--preview-json", start.ArgumentList[1]);
        Assert.EndsWith("Hub.SyncWorker.dll", start.ArgumentList[0]);
        Assert.DoesNotContain("ServiceKey", string.Join(" ", start.ArgumentList));
    }
}

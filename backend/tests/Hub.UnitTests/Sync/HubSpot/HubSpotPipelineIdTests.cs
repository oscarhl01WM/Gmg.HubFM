using Hub.Business.Sync.HubSpot;
using Xunit;

namespace Hub.UnitTests.Sync.HubSpot;

public sealed class HubSpotPipelineIdTests
{
    [Theory]
    [InlineData("default")]
    [InlineData("pipeline-001")]
    public void Require_PreservesValidOpaqueId(string pipeline)
    {
        Assert.Equal(pipeline, HubSpotPipelineId.Require(pipeline));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" pipeline")]
    [InlineData("pipeline\n")]
    public void Require_RejectsInvalidId(string? pipeline)
    {
        Assert.Throws<ArgumentException>(() => HubSpotPipelineId.Require(pipeline));
    }
}

using Hub.Api.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class LocalSyncBatchProcessTests
{
    [Fact]
    public void CompleteBatch_ParsesEligibleAndRejectedDeals()
    {
        var result = LocalSyncBatchProcess.Parse("""
            {"isComplete":true,"items":[{"dealId":"a","contactId":"c","eligible":true},
            {"dealId":"b","contactId":null,"eligible":false}]}
            """, 0);
        Assert.True(result.IsComplete);
        Assert.Equal(2, result.Items.Count);
        Assert.False(result.Items[1].Eligible);
    }

    [Theory]
    [InlineData("{\"isComplete\":false,\"items\":[{\"dealId\":\"a\",\"contactId\":\"c\",\"eligible\":true}]}", 2)]
    [InlineData("{\"isComplete\":true,\"items\":[{\"dealId\":\"a\",\"contactId\":null,\"eligible\":true}]}", 0)]
    [InlineData("{\"isComplete\":true,\"items\":[]}", 2)]
    [InlineData("not-json", 0)]
    public void InvalidBatch_IsRejectedWithoutReturningSourceData(string json, int exitCode)
    {
        Assert.Throws<InvalidOperationException>(() => LocalSyncBatchProcess.Parse(json, exitCode));
    }
}

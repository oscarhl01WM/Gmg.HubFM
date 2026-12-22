using Hub.Api.Development;
using Xunit;

namespace Hub.UnitTests.Development;

public sealed class LocalPreviewReportTests
{
    [Fact]
    public void ValidReport_ContainsOnlyExpectedAggregates()
    {
        const string json = """
            {"isComplete":true,"environment":"Development","pipelineId":"default","total":2,"archived":0,
             "active":1,"historical":1,"unknownState":0,"noContact":0,"oneContact":2,"multipleContacts":0,
             "activeConflicts":0,"failure":null,"failureStage":null,"failureArchived":null,"secret":"ignore"}
            """;
        var result = LocalPreviewReport.Parse(json, 0);
        Assert.Equal(2, result.Total);
        Assert.Equal("default", result.PipelineId);
    }

    [Theory]
    [InlineData("{}", 0)]
    [InlineData("not-json", 0)]
    [InlineData("""
        {"isComplete":true,"environment":"Production","pipelineId":"default","total":0,"archived":0,
         "active":0,"historical":0,"unknownState":0,"noContact":0,"oneContact":0,"multipleContacts":0,
         "activeConflicts":0,"failure":null,"failureStage":null,"failureArchived":null}
        """, 0)]
    [InlineData("""
        {"isComplete":true,"environment":"Development","pipelineId":"default","total":1,"archived":0,
         "active":0,"historical":0,"unknownState":0,"noContact":0,"oneContact":0,"multipleContacts":0,
         "activeConflicts":0,"failure":null,"failureStage":null,"failureArchived":null}
        """, 0)]
    [InlineData("""
        {"isComplete":true,"environment":"Development","pipelineId":"default","total":0,"archived":0,
         "active":0,"historical":0,"unknownState":0,"noContact":0,"oneContact":0,"multipleContacts":0,
         "activeConflicts":0,"failure":null,"failureStage":null,"failureArchived":null}
        """, 2)]
    public void InvalidOrInconsistentReport_IsRejected(string json, int exitCode)
    {
        Assert.Throws<InvalidOperationException>(() => LocalPreviewReport.Parse(json, exitCode));
    }
}

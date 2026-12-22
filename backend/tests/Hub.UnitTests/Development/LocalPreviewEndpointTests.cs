using Hub.Api.Development;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace Hub.UnitTests.Development;

public sealed class LocalPreviewEndpointTests
{
    [Fact]
    public async Task SuccessfulPreview_ReturnsAggregatedReport()
    {
        var response = await LocalPreviewEndpoint.HandleAsync(new LocalPreviewRunner(new Process(false)), new DefaultHttpContext());
        var ok = Assert.IsType<Ok<LocalPreviewReport>>(response);
        Assert.Equal(2, ok.Value!.Total);
    }

    [Fact]
    public async Task ProcessError_ReturnsSanitizedUnavailable()
    {
        var response = await LocalPreviewEndpoint.HandleAsync(new LocalPreviewRunner(new Process(true)), new DefaultHttpContext());
        var problem = Assert.IsType<ProblemHttpResult>(response);
        Assert.Equal(503, problem.StatusCode);
        Assert.DoesNotContain("detalle interno", problem.ProblemDetails.Title);
    }

    private sealed class Process(bool fail) : ILocalPreviewProcess
    {
        public Task<LocalPreviewReport> RunAsync(CancellationToken cancellationToken)
        {
            if (fail) throw new InvalidOperationException("detalle interno simulado");
            return Task.FromResult(new LocalPreviewReport(true, "Development", "default", 2, 0, 1, 1, 0, 0, 2, 0, 0, null, null, null));
        }
    }
}

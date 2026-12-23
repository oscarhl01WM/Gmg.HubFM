using System.Net;
using Hub.Api.Sync;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Hub.UnitTests.Sync;

public sealed class HubSpotSyncSourceTests
{
    [Fact]
    public async Task MissingConfiguration_DisablesReading()
    {
        var source = new HubSpotSyncSource(new Factory(), Config(null, null));
        Assert.False(source.IsAvailable);
        await Assert.ThrowsAsync<InvalidOperationException>(() => source.ReadAsync(default));
    }

    [Fact]
    public async Task ConfiguredSource_ReadsAndClassifiesWithoutWorker()
    {
        var source = new HubSpotSyncSource(new Factory(), Config("pipeline", "synthetic-key"));
        Assert.True(source.IsAvailable);
        var result = await source.ReadAsync(default);
        var item = Assert.Single(result.Items);
        Assert.True(result.IsComplete);
        Assert.True(item.Eligible);
        Assert.Equal("contact", item.ContactId);
    }

    private static IConfiguration Config(string? pipeline, string? key) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { ["HubSpot:PipelineId"] = pipeline, ["HubSpot:ServiceKey"] = key }).Build();

    private sealed class Factory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(new Handler()) { BaseAddress = new Uri("https://example.test") };
    }

    private sealed class Handler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var json = request.Method == HttpMethod.Post
                ? """{"total":1,"results":[{"id":"deal","properties":{"pipeline":"pipeline","estado":"Activo"}}]}"""
                : """{"results":[{"toObjectId":"contact"}]}""";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }
}

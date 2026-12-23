using Hub.Api.Sync;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Hub.Business.Sync.HubSpot;
using Xunit;

namespace Hub.UnitTests.Sync.HubSpot;

public sealed class HubSpotHttpSourceTests
{
    [Fact]
    public async Task Search_UsesPipelineFilterAndFollowsCursor()
    {
        var handler = new FakeHandler(_ => Json("""
            {"total": 2, "results":[{"id":"deal-a","properties":{"pipeline":"713763098","estado":"Activo"}}],
             "paging":{"next":{"after":"cursor-1"}}}
            """));
        var source = CreateSource(handler);

        var result = await source.ReadDealsAsync(false, "20", default);

        Assert.Equal("cursor-1", result.NextCursor);
        Assert.Equal("deal-a", Assert.Single(result.Items).DealId);
        Assert.Equal(HttpMethod.Post, Assert.Single(handler.Methods));
        Assert.Contains("/crm/objects/2026-09/deals/search", Assert.Single(handler.Paths));
        Assert.Contains("\"pipeline\"", handler.Bodies[0]);
        Assert.Contains("713763098", handler.Bodies[0]);
        Assert.Contains("\"after\":\"20\"", handler.Bodies[0]);
        Assert.DoesNotContain("periodo_de_ingreso", handler.Bodies[0]);
    }

    [Fact]
    public async Task Search_UsesConfiguredPipelineInsteadOfDevelopmentPipeline()
    {
        var handler = new FakeHandler(_ => Json("""{"total":0,"results":[]}"""));

        await CreateSource(handler, "staging-pipeline").ReadDealsAsync(false, null, default);

        Assert.Contains("staging-pipeline", Assert.Single(handler.Bodies));
        Assert.DoesNotContain("713763098", handler.Bodies[0]);
    }

    [Fact]
    public async Task ArchivedDeals_AreRejectedWithoutCallingHubSpot()
    {
        var handler = new FakeHandler(_ => Json("{}"));

        await Assert.ThrowsAsync<ArgumentException>(
            () => CreateSource(handler).ReadDealsAsync(true, null, default));

        Assert.Empty(handler.Paths);
    }

    [Fact]
    public async Task AssociationPage_ReadsIdsAndPaging()
    {
        var handler = new FakeHandler(_ => Json("""
            {"results":[{"toObjectId":123},{"toObjectId":"456"}], "paging":{"next":{"after":"next"}}}
            """));

        var result = await CreateSource(handler).ReadContactIdsAsync("deal-a", "first", default);

        Assert.Equal(new[] { "123", "456" }, result.Items);
        Assert.Equal("next", result.NextCursor);
        Assert.Contains("after=first", Assert.Single(handler.Paths));
        Assert.Equal(HttpMethod.Get, Assert.Single(handler.Methods));
    }

    [Fact]
    public async Task RateLimit_ReturnsTypedTransientWithRetryAfter()
    {
        var handler = new FakeHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(2));
            return response;
        });

        var error = await Assert.ThrowsAsync<HubSpotTransientException>(
            () => CreateSource(handler).ReadDealsAsync(false, null, default));

        Assert.Equal(TimeSpan.FromSeconds(2), error.RetryAfter);
    }

    [Fact]
    public async Task SearchLimit_IsNotReportedAsComplete()
    {
        var handler = new FakeHandler(_ => Json("""{"total":10000,"results":[]}"""));
        var error = await Assert.ThrowsAsync<HubSpotSourceException>(
            () => CreateSource(handler).ReadDealsAsync(false, null, default));
        Assert.Equal(HubSpotFailure.SearchLimit, error.Failure);
    }

    [Fact]
    public async Task ForbiddenResponse_IsSanitized()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        { Content = new StringContent("contenido privado simulado") });

        var error = await Assert.ThrowsAsync<HubSpotSourceException>(
            () => CreateSource(handler).ReadDealsAsync(false, null, default));

        Assert.Equal(HubSpotFailure.Forbidden, error.Failure);
        Assert.DoesNotContain("contenido privado", error.Message);
    }

    [Fact]
    public async Task AssociationResponseMissingResults_IsNotTreatedAsEmpty()
    {
        var handler = new FakeHandler(_ => Json("{}"));
        var error = await Assert.ThrowsAsync<HubSpotSourceException>(
            () => CreateSource(handler).ReadContactIdsAsync("deal-a", null, default));
        Assert.Equal(HubSpotFailure.InvalidResponse, error.Failure);
    }

    [Fact]
    public async Task UnauthorizedResponse_HasSafeClassification()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var error = await Assert.ThrowsAsync<HubSpotSourceException>(
            () => CreateSource(handler).ReadDealsAsync(false, null, default));
        Assert.Equal(HubSpotFailure.Unauthorized, error.Failure);
    }

    private static HubSpotHttpSource CreateSource(FakeHandler handler, string pipelineId = "713763098") =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") }, pipelineId);

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        public List<HttpMethod> Methods { get; } = [];
        public List<string> Paths { get; } = [];
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Methods.Add(request.Method);
            Paths.Add(request.RequestUri!.PathAndQuery);
            Bodies.Add(request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken));
            return response(request);
        }
    }
}

using System.Net;
using System.Text;
using Hub.Api.ActivityTypes;
using Hub.Business.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class HubSpotPropertyClientTests
{
    [Theory]
    [InlineData("text", "text")]
    [InlineData("textarea", "textarea")]
    [InlineData("phonenumber", "phoneNumber")]
    public async Task ReadsSupportedStringMetadataWithoutOptions(string fieldType, string expected)
    {
        var handler = new FakeHandler(_ => Json($$"""{"name":"propiedad","label":"Propiedad","type":"string","fieldType":"{{fieldType}}","options":[]}"""));
        var result = await CreateClient(handler).FindAsync("propiedad", default);

        Assert.Equal(PropertyLookupStatus.Found, result.Status);
        Assert.Equal(expected, result.Property!.PropertyType);
        Assert.Equal("propiedad", result.Property.InternalName);
        Assert.Null(result.Property.Options);
        Assert.Equal(HttpMethod.Get, handler.Method);
        Assert.Equal("/crm/v3/properties/deals/propiedad", handler.Path);
    }

    [Theory]
    [InlineData("checkbox", "multiSelect")]
    [InlineData("select", "select")]
    [InlineData("radio", "select")]
    public async Task ReadsSelectionAndCopiesTheHiddenFlag(string fieldType, string expectedType)
    {
        var handler = new FakeHandler(_ => Json($$"""{"name":"campo","label":"Campo","type":"enumeration","fieldType":"{{fieldType}}","externalOptions":false,"options":[{"value":"a","label":"A","hidden":false}]}"""));
        var result = await CreateClient(handler).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.Found, result.Status);
        Assert.Equal(expectedType, result.Property!.PropertyType);
        var option = Assert.Single(result.Property.Options!);
        Assert.Equal("a", option.Value);
        Assert.False(option.Hidden);
    }

    [Fact]
    public async Task ReturnsEachOptionHiddenFlagWithoutUsingThePropertyArchivedFlag()
    {
        var handler = new FakeHandler(_ => Json("""
            {"name":"campo","label":"Campo","type":"enumeration","fieldType":"select",
             "externalOptions":false,"archived":false,"options":[
               {"value":"vigente","label":"Vigente","hidden":false},
               {"value":"anterior","label":"Anterior","hidden":true}]}
            """));
        var result = await CreateClient(handler).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.Found, result.Status);
        Assert.False(result.Property!.Options![0].Hidden);
        Assert.True(result.Property.Options[1].Hidden);
    }

    [Fact]
    public async Task AcceptsAnExplicitEmptyOptionsArray()
    {
        var handler = new FakeHandler(_ => Json("""
            {"name":"campo","label":"Campo","type":"enumeration","fieldType":"select",
             "externalOptions":false,"options":[]}
            """));
        var result = await CreateClient(handler).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.Found, result.Status);
        Assert.Empty(result.Property!.Options!);
    }

    [Theory]
    [InlineData("\"externalOptions\":true,\"options\":[]")]
    [InlineData("\"options\":[]")]
    [InlineData("\"externalOptions\":false")]
    [InlineData("\"externalOptions\":false,\"options\":null")]
    [InlineData("\"externalOptions\":false,\"options\":[{\"value\":\"a\",\"label\":\"A\"}]")]
    [InlineData("\"externalOptions\":false,\"options\":[{\"value\":\"a\",\"label\":\"A\",\"hidden\":null}]")]
    [InlineData("\"externalOptions\":false,\"options\":[{\"value\":\"a\",\"label\":\"A\",\"hidden\":false},{\"value\":\"a\",\"label\":\"B\",\"hidden\":true}]")]
    public async Task RejectsExternalAmbiguousOrMalformedOptions(string fragment)
    {
        var handler = new FakeHandler(_ => Json($$"""{"name":"campo","label":"Campo","type":"enumeration","fieldType":"select",{{fragment}}}"""));
        var result = await CreateClient(handler).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.InvalidResponse, result.Status);
        Assert.Null(result.Property);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("no es JSON")]
    [InlineData("{\"name\":\"campo\",\"label\":\"Campo\",\"type\":\"string\"}")]
    public async Task RejectsIncompleteOrInvalidResponses(string content)
    {
        var result = await CreateClient(new FakeHandler(_ => Json(content))).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.InvalidResponse, result.Status);
    }

    [Fact]
    public async Task AcceptsDifferentCapitalizationAndPreservesCanonicalName()
    {
        var handler = new FakeHandler(_ => Json("{\"name\":\"campo\",\"label\":\"Campo\",\"type\":\"string\",\"fieldType\":\"text\"}"));
        var result = await CreateClient(handler).FindAsync("CAMPO", default);
        Assert.Equal(PropertyLookupStatus.Found, result.Status);
        Assert.Equal("campo", result.Property!.InternalName);
    }

    [Theory]
    [InlineData("otro")]
    [InlineData("cámpo")]
    [InlineData("campo_extra")]
    public async Task RejectsDifferentReturnedNames(string requested)
    {
        var handler = new FakeHandler(_ => Json("{\"name\":\"campo\",\"label\":\"Campo\",\"type\":\"string\",\"fieldType\":\"text\"}"));
        var result = await CreateClient(handler).FindAsync(requested, default);
        Assert.Equal(PropertyLookupStatus.InvalidResponse, result.Status);
    }

    [Fact]
    public async Task UnknownTypeIsUnsupported()
    {
        var handler = new FakeHandler(_ => Json("{\"name\":\"campo\",\"label\":\"Campo\",\"type\":\"number\",\"fieldType\":\"number\"}"));
        Assert.Equal(PropertyLookupStatus.Unsupported, (await CreateClient(handler).FindAsync("campo", default)).Status);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, PropertyLookupStatus.NotFound)]
    [InlineData(HttpStatusCode.Forbidden, PropertyLookupStatus.Unavailable)]
    public async Task DistinguishesNotFoundFromAccessFailure(HttpStatusCode status, PropertyLookupStatus expected)
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(status) { Content = new StringContent("detalle privado simulado") });
        var result = await CreateClient(handler).FindAsync("campo", default);
        Assert.Equal(expected, result.Status);
        Assert.Null(result.Property);
        Assert.Equal(1, handler.Calls);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task RetriesTransientResponsesAndStopsAfterThreeAttempts(HttpStatusCode status)
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(status));
        var delays = new List<TimeSpan>();
        var result = await CreateClient(handler, (delay, _) => { delays.Add(delay); return Task.CompletedTask; }).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.Unavailable, result.Status);
        Assert.Equal(3, handler.Calls);
        Assert.Equal(2, delays.Count);
    }

    [Fact]
    public async Task ATransientErrorCanRecover()
    {
        var handler = new FakeHandler(call => call == 1 ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) :
            Json("{\"name\":\"campo\",\"label\":\"Campo\",\"type\":\"string\",\"fieldType\":\"text\"}"));
        var result = await CreateClient(handler, (_, _) => Task.CompletedTask).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.Found, result.Status);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task ALongRetryAfterDoesNotDelayOrRetry()
    {
        var handler = new FakeHandler(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromMinutes(1));
            return response;
        });
        var delays = 0;
        var result = await CreateClient(handler, (_, _) => { delays++; return Task.CompletedTask; }).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.Unavailable, result.Status);
        Assert.Equal(1, handler.Calls);
        Assert.Equal(0, delays);
    }

    [Fact]
    public async Task NetworkFailureReturnsSafeUnavailableResult()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("detalle privado simulado"));
        var result = await CreateClient(handler).FindAsync("campo", default);
        Assert.Equal(PropertyLookupStatus.Unavailable, result.Status);
        Assert.Null(result.Property);
    }

    [Fact]
    public async Task EscapesTheNameWithinThePropertyPath()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        var result = await CreateClient(handler).FindAsync("a/b?c", default);
        Assert.Equal(PropertyLookupStatus.NotFound, result.Status);
        Assert.Equal("/crm/v3/properties/deals/a%2Fb%3Fc", handler.Path);
    }

    [Fact]
    public async Task CancellationPropagatesWithoutRetry()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var handler = new FakeHandler(_ => Json("{}"));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => CreateClient(handler).FindAsync("campo", cancellation.Token));
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(".")]
    [InlineData("..")]
    public async Task RejectsInvalidPathNamesWithoutContactingProvider(string name)
    {
        var handler = new FakeHandler(_ => Json("{}"));
        var result = await CreateClient(handler).FindAsync(name, default);
        Assert.Equal(PropertyLookupStatus.InvalidInput, result.Status);
        Assert.Equal(0, handler.Calls);
    }

    private static HubSpotPropertyClient CreateClient(FakeHandler handler, Func<TimeSpan, CancellationToken, Task>? delay = null) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") }, delay);
    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    private sealed class FakeHandler(Func<int, HttpResponseMessage> response) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        public string? Path { get; private set; }
        public HttpMethod? Method { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Path = request.RequestUri?.AbsolutePath;
            Method = request.Method;
            return Task.FromResult(response(Calls));
        }
    }
}

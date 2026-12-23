using System.Net;
using Hub.Api.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class HubSpotOwnerLookupClientTests
{
    [Fact]
    public async Task FindsOwnerByEmailAndUsesOwnerIdInsteadOfUserId()
    {
        var handler = new FakeHandler(request =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Contains("email=coord%40example.test", request.RequestUri!.Query, StringComparison.OrdinalIgnoreCase);
            return Json("{\"results\":[{\"id\":\"owner-a\",\"userId\":54321,\"email\":\"coord@example.test\",\"firstName\":\"Persona\",\"lastName\":\"Coordinadora\"}]}");
        });
        var client = CreateClient(handler);

        var owner = await client.FindByEmailAsync("coord@example.test", default);

        Assert.NotNull(owner);
        Assert.Equal("owner-a", owner.Id);
        Assert.Equal("Persona Coordinadora", owner.Name);
        Assert.Equal("coord@example.test", owner.Email);
    }

    [Fact]
    public async Task ReturnsNullWhenNoOwnerMatchesTheEmail()
    {
        var client = CreateClient(new FakeHandler(_ => Json("{\"results\":[]}")));

        Assert.Null(await client.FindByEmailAsync("coord@example.test", default));
    }

    [Fact]
    public async Task RejectsAmbiguousOwnerLookup()
    {
        var client = CreateClient(new FakeHandler(_ => Json("{\"results\":[{\"id\":\"owner-a\",\"email\":\"coord@example.test\"},{\"id\":\"owner-b\",\"email\":\"coord@example.test\"}]}")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.FindByEmailAsync("coord@example.test", default));
    }

    [Fact]
    public async Task RejectsOwnerWithDifferentEmail()
    {
        var client = CreateClient(new FakeHandler(_ => Json("{\"results\":[{\"id\":\"owner-a\",\"email\":\"other@example.test\"}]}")));

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.FindByEmailAsync("coord@example.test", default));
    }

    [Fact]
    public async Task HttpFailureDoesNotExposeResponseBody()
    {
        var client = CreateClient(new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        { Content = new StringContent("detalle interno simulado") }));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => client.FindByEmailAsync("coord@example.test", default));

        Assert.DoesNotContain("detalle interno", error.Message);
    }

    private static HubSpotOwnerLookupClient CreateClient(FakeHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") });

    private static HttpResponseMessage Json(string content) => new(HttpStatusCode.OK)
    { Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json") };

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }
}

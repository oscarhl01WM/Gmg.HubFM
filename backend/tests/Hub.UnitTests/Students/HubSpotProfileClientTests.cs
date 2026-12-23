using System.Net;
using System.Text;
using Hub.Api.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class HubSpotProfileClientTests
{
    [Fact]
    public async Task DirectoryReadsOnlyTheContactFieldsNeededForTheList()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":\"Nombre\",\"lastname\":\"Apellido\",\"cedula\":\"identidad-sintetica\"}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":\"Área\",\"coordinador_a_cargo\":null}}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });

        var profile = await CreateClient(handler).ReadDirectoryAsync("deal-a", "contact-a", default);

        Assert.Equal("Nombre", profile.FirstName);
        Assert.Equal("Apellido", profile.LastName);
        Assert.Equal("identidad-sintetica", profile.Identification);
        Assert.Equal("Área", profile.Specialty);
        Assert.Null(profile.Email);
        Assert.Null(profile.Phone);
        Assert.Contains(handler.Paths, path => Uri.UnescapeDataString(path) ==
            "/crm/v3/objects/contacts/contact-a?properties=firstname,lastname,cedula");
        Assert.Contains(handler.Paths, path => Uri.UnescapeDataString(path) ==
            "/crm/v3/objects/deals/deal-a?properties=especialidad_tecnico,especialidad,coordinador_a_cargo");
    }

    [Fact]
    public async Task DirectoryRejectsMissingRequiredContactProperty()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":\"Nombre\",\"lastname\":\"Apellido\"}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":null}}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(handler).ReadDirectoryAsync("deal-a", "contact-a", default));
    }

    [Fact]
    public async Task ReadsMappedFieldsAndOwnerIdWithoutExposingOtherFields()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":\"Nombre\",\"lastname\":\"Apellido\",\"cedula\":\"identidad-sintetica\",\"email\":\"persona@example.test\",\"telefono_celular\":\"8000\",\"other\":\"ignored\"}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":\"Área técnica\",\"especialidad\":\"Área general\",\"coordinador_a_cargo\":\"owner-a\"}}"),
            "/crm/v3/owners/owner-a" => Json("{\"id\":\"owner-a\",\"userId\":\"different\",\"email\":\"coord@example.test\",\"firstName\":\"Persona\",\"lastName\":\"Coordinadora\",\"archived\":false}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });
        var client = CreateClient(handler);

        var profile = await client.ReadAsync("deal-a", "contact-a", default);

        Assert.Equal("Nombre", profile.FirstName);
        Assert.Equal("Apellido", profile.LastName);
        Assert.Equal("identidad-sintetica", profile.Identification);
        Assert.Equal("Área técnica", profile.Specialty);
        Assert.Equal("persona@example.test", profile.Email);
        Assert.Equal("8000", profile.Phone);
        Assert.Equal("owner-a", profile.CoordinatorId);
        Assert.Equal("coord@example.test", profile.CoordinatorEmail);
        Assert.Equal("Persona Coordinadora", profile.CoordinatorName);
        Assert.True(profile.CoordinatorActive);
        Assert.All(handler.Methods, method => Assert.Equal(HttpMethod.Get, method));
        Assert.Contains(handler.Paths, path => path.Contains("properties=firstname%2Clastname%2Ccedula%2Cemail%2Ctelefono_celular", StringComparison.OrdinalIgnoreCase)
            || path.Contains("properties=firstname,lastname,cedula,email,telefono_celular", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(handler.Paths, path => path.Contains("properties=especialidad_tecnico%2Cespecialidad%2Ccoordinador_a_cargo", StringComparison.OrdinalIgnoreCase)
            || path.Contains("properties=especialidad_tecnico,especialidad,coordinador_a_cargo", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task MissingLastNameValueIsPreservedAsEmpty()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":\"Nombre\",\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":null}}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });

        var profile = await CreateClient(handler).ReadAsync("deal-a", "contact-a", default);

        Assert.Null(profile.LastName);
        Assert.Null(profile.Email);
        Assert.Null(profile.CoordinatorId);
    }

    [Fact]
    public async Task MissingEmailPropertyIsReportedAsUnavailable()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"telefono_celular\":null}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":null}}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(handler).ReadAsync("deal-a", "contact-a", default));
    }

    [Theory]
    [InlineData("", "Área general")]
    [InlineData(null, "Área general")]
    [InlineData("Área técnica", "Área técnica")]
    public async Task SpecialtyUsesTechnicalValueAndFallsBackWhenEmpty(string? technical, string expected)
    {
        var specialtyJson = System.Text.Json.JsonSerializer.Serialize(new
        {
            id = "deal-a",
            properties = new { especialidad_tecnico = technical, especialidad = "Área general", coordinador_a_cargo = (string?)null }
        });
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}"),
            "/crm/v3/objects/deals/deal-a" => Json(specialtyJson),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });

        var profile = await CreateClient(handler).ReadAsync("deal-a", "contact-a", default);

        Assert.Equal(expected, profile.Specialty);
    }

    [Theory]
    [InlineData("default", "Activo", "Activo")]
    [InlineData("otro", "Activo", null)]
    [InlineData("default", null, null)]
    public async Task ReadsStateOnlyForTheConfiguredPipeline(string pipeline, string? state, string? expected)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new { id = "deal-a", properties = new { pipeline, estado = state } });
        var handler = new FakeHandler(_ => Json(json));
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") }, pipelineId: "default");
        Assert.Equal(expected, await client.ReadStateAsync("deal-a", default));
    }

    [Fact]
    public async Task ArchivedOrMissingDealDoesNotTriggerArchivedLookup()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") }, pipelineId: "default");
        Assert.Null(await client.ReadStateAsync("deal-a", default));
        Assert.Single(handler.Paths);
        Assert.DoesNotContain("archived", handler.Paths[0]);
    }

    [Fact]
    public async Task DealMarkedArchivedIsNotShownEvenIfReturned()
    {
        var handler = new FakeHandler(_ => Json("{\"id\":\"deal-a\",\"archived\":true,\"properties\":{\"pipeline\":\"default\",\"estado\":\"Activo\"}}"));
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") }, pipelineId: "default");
        Assert.Null(await client.ReadStateAsync("deal-a", default));
    }

    [Fact]
    public async Task ReadsStatesInBatchesAndExcludesOtherPipelines()
    {
        var count = 0;
        var handler = new FakeHandler(request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            var first = count++ * 100;
            var size = first == 0 ? 100 : 1;
            var results = Enumerable.Range(first, size).Select(i => new
            {
                id = $"deal-{i}", properties = new { estado = "Activo", pipeline = i == 100 ? "otro" : "default" }
            });
            return Json(System.Text.Json.JsonSerializer.Serialize(new { status = "COMPLETE", results }));
        });
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") }, pipelineId: "default");
        var states = await client.ReadStatesAsync(Enumerable.Range(0, 101).Select(i => $"deal-{i}").ToArray(), default);
        Assert.Equal(101, states.Count);
        Assert.Equal("Activo", states["deal-0"]);
        Assert.Null(states["deal-100"]);
        Assert.Equal(2, handler.Methods.Count);
    }

    [Fact]
    public async Task PartialBatchChecksMissingDealWithoutReadingArchivedRecords()
    {
        var handler = new FakeHandler(request => request.Method == HttpMethod.Post
            ? Json("{\"status\":\"COMPLETE\",\"results\":[]}") : new HttpResponseMessage(HttpStatusCode.NotFound));
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") }, pipelineId: "default");
        var states = await client.ReadStatesAsync(["deal-a"], default);
        Assert.Null(states["deal-a"]);
        Assert.Equal(new[] { HttpMethod.Post, HttpMethod.Get }, handler.Methods);
        Assert.DoesNotContain(handler.Paths, path => path.Contains("archived=true", StringComparison.Ordinal));
    }

    [Fact]
    public async Task IncompleteBatchDoesNotReturnPartialStates()
    {
        var handler = new FakeHandler(_ => Json("{\"status\":\"PENDING\",\"results\":[]}"));
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") }, pipelineId: "default");
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.ReadStatesAsync(["deal-a"], default));
    }

    [Fact]
    public async Task MissingOwner_DoesNotGrantActiveStatus()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":\"owner-a\"}}"),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound)
        });

        var profile = await CreateClient(handler).ReadAsync("deal-a", "contact-a", default);

        Assert.Null(profile.CoordinatorActive);
        Assert.Null(profile.CoordinatorEmail);
    }

    [Fact]
    public async Task ArchivedOwner_IsInactive()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":\"owner-a\"}}"),
            _ => Json("{\"id\":\"owner-a\",\"email\":\"coord@example.test\",\"archived\":true,\"userId\":null}")
        });

        var profile = await CreateClient(handler).ReadAsync("deal-a", "contact-a", default);

        Assert.False(profile.CoordinatorActive);
    }

    [Theory]
    [InlineData("{\"id\":\"owner-a\",\"archived\":false,\"userId\":7}", true)]
    [InlineData("{\"id\":\"owner-a\",\"userId\":7}", null)]
    [InlineData("{\"id\":\"owner-a\",\"archived\":false,\"userId\":null}", null)]
    public async Task MissingEmailOrStatus_IsHandledWithoutGrantingExtraData(string ownerJson, bool? expectedActive)
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":\"owner-a\"}}"),
            _ => Json(ownerJson)
        });

        var profile = await CreateClient(handler).ReadAsync("deal-a", "contact-a", default);

        Assert.Equal(expectedActive, profile.CoordinatorActive);
        Assert.Null(profile.CoordinatorEmail);
    }

    [Fact]
    public async Task ArchivedDeal_IsRequestedSeparatelyAfterNotFound()
    {
        var handler = new FakeHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/contact-a", StringComparison.Ordinal))
                return Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}");
            if (request.RequestUri.Query.Contains("archived=true", StringComparison.Ordinal))
                return Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":null}}");
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var profile = await CreateClient(handler).ReadAsync("deal-a", "contact-a", default);

        Assert.Null(profile.CoordinatorEmail);
        Assert.Contains(handler.Paths, path => path.Contains("archived=true", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UnexpectedOwnerId_IsNotAccepted()
    {
        var handler = new FakeHandler(request => request.RequestUri!.AbsolutePath switch
        {
            "/crm/v3/objects/contacts/contact-a" => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}"),
            "/crm/v3/objects/deals/deal-a" => Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":\"owner-a\"}}"),
            _ => Json("{\"id\":\"other\",\"email\":\"coord@example.test\",\"archived\":false}")
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(handler).ReadAsync("deal-a", "contact-a", default));
    }

    [Fact]
    public async Task UnknownProperty_IsReportedAsUnavailable()
    {
        var handler = new FakeHandler(_ => Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":\"Nombre\"}}"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(handler).ReadAsync("deal-a", "contact-a", default));
    }

    [Fact]
    public async Task HttpFailure_DoesNotExposeResponseBody()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)
        { Content = new StringContent("detalle interno simulado") });
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(handler).ReadAsync("deal-a", "contact-a", default));
        Assert.DoesNotContain("detalle interno", error.Message);
    }

    [Fact]
    public async Task WrongContactId_IsNotAccepted()
    {
        var handler = new FakeHandler(_ => Json("{\"id\":\"other\",\"properties\":{\"firstname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(handler).ReadAsync("deal-a", "contact-a", default));
    }

    [Fact]
    public async Task TransportFailure_DoesNotExposeInternalDetails()
    {
        var handler = new FakeHandler(_ => throw new HttpRequestException("detalle interno simulado"));
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => CreateClient(handler).ReadAsync("deal-a", "contact-a", default));
        Assert.DoesNotContain("detalle interno", error.Message);
    }

    [Fact]
    public async Task RateLimit_IsRetriedUsingRetryAfter()
    {
        var requests = 0;
        var delays = new List<TimeSpan>();
        var handler = new FakeHandler(request =>
        {
            if (request.RequestUri!.AbsolutePath.EndsWith("/contact-a", StringComparison.Ordinal))
            {
                if (++requests == 1)
                {
                    var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
                    response.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
                    return response;
                }
                return Json("{\"id\":\"contact-a\",\"properties\":{\"firstname\":null,\"lastname\":null,\"cedula\":null,\"email\":null,\"telefono_celular\":null}}");
            }
            return Json("{\"id\":\"deal-a\",\"properties\":{\"especialidad_tecnico\":null,\"especialidad\":null,\"coordinador_a_cargo\":null}}");
        });
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") },
            (delay, _) => { delays.Add(delay); return Task.CompletedTask; });

        await client.ReadAsync("deal-a", "contact-a", default);

        Assert.Equal(2, requests);
        Assert.Equal(new[] { TimeSpan.FromSeconds(1) }, delays);
    }

    [Fact]
    public async Task ExhaustedRetries_ReturnUnavailable()
    {
        var handler = new FakeHandler(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        var client = new HubSpotProfileClient(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") },
            (_, _) => Task.CompletedTask);

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.ReadAsync("deal-a", "contact-a", default));

        Assert.Equal(3, handler.Methods.Count);
    }

    private static HubSpotProfileClient CreateClient(FakeHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") });

    private static HttpResponseMessage Json(string body) => new(HttpStatusCode.OK)
    { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class FakeHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        public List<HttpMethod> Methods { get; } = [];
        public List<string> Paths { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Methods.Add(request.Method);
            Paths.Add(request.RequestUri!.PathAndQuery);
            return Task.FromResult(response(request));
        }
    }
}

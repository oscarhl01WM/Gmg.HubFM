using System.Net;
using Hub.SyncWorker;
using Xunit;

namespace Hub.SyncWorker.UnitTests;

public sealed class WorkerRunnerTests
{
    [Fact]
    public async Task ValidSession_StartsOnceAndClosesSession()
    {
        var handler = new Handler(request => request.Method == HttpMethod.Delete ? Reply(HttpStatusCode.NoContent, "") :
            request.RequestUri!.AbsolutePath.EndsWith("session", StringComparison.Ordinal)
                ? Reply(HttpStatusCode.OK, """{"role":"SuperAdmin","mustChangePassword":false}""")
                : Reply(HttpStatusCode.Accepted, """{"executionId":"b48d78f5-8bbb-4c5b-8b60-fc16b73dbf6b","status":"running"}"""));
        var (result, output, errors) = await Run(handler);
        Assert.Equal(0, result);
        Assert.Contains("b48d78f5-8bbb-4c5b-8b60-fc16b73dbf6b", output);
        Assert.Empty(errors);
        Assert.Equal(new[] { "POST /api/v1/auth/session", "POST /api/v1/student-synchronizations", "DELETE /api/v1/auth/session" }, handler.Requests);
        Assert.All(handler.Origins, origin => Assert.Equal("https://frontend.test", origin));
    }

    [Fact]
    public async Task LoginRejected_DoesNotStartOrLeakResponse()
    {
        var handler = new Handler(_ => Reply(HttpStatusCode.Unauthorized, "respuesta privada"));
        var (result, output, error) = await Run(handler);
        Assert.Equal(1, result);
        Assert.Single(handler.Requests);
        Assert.Empty(output);
        Assert.DoesNotContain("respuesta privada", error);
        Assert.DoesNotContain("synthetic-password", error);
    }

    [Theory]
    [InlineData("""{"role":"Coordination","mustChangePassword":false}""")]
    [InlineData("""{"role":"SuperAdmin","mustChangePassword":true}""")]
    [InlineData("""{"role":"SuperAdmin"}""")]
    [InlineData("no-json")]
    public async Task UnauthorizedOrInvalidSession_DoesNotStartAndClosesSession(string body)
    {
        var handler = new Handler(request => request.Method == HttpMethod.Delete
            ? Reply(HttpStatusCode.NoContent, "") : Reply(HttpStatusCode.OK, body));
        var (result, _, _) = await Run(handler);
        Assert.Equal(1, result);
        Assert.Equal(new[] { "POST /api/v1/auth/session", "DELETE /api/v1/auth/session" }, handler.Requests);
    }

    [Fact]
    public async Task Conflict_ReportsRunningWithoutRetry()
    {
        var handler = new Handler(request => request.Method == HttpMethod.Delete ? Reply(HttpStatusCode.NoContent, "") :
            request.RequestUri!.AbsolutePath.EndsWith("session", StringComparison.Ordinal)
                ? Reply(HttpStatusCode.OK, """{"role":"SuperAdmin","mustChangePassword":false}""")
                : Reply(HttpStatusCode.Conflict, "detalle privado"));
        var (result, _, error) = await Run(handler);
        Assert.Equal(1, result);
        Assert.Contains("en curso", error);
        Assert.Equal(3, handler.Requests.Count);
        Assert.DoesNotContain("detalle privado", error);
    }

    [Fact]
    public async Task UnknownStartOutcome_AdvisesCheckingBeforeRetry()
    {
        var handler = new Handler(request => request.Method == HttpMethod.Delete ? Reply(HttpStatusCode.NoContent, "") :
            request.RequestUri!.AbsolutePath.EndsWith("session", StringComparison.Ordinal)
                ? Reply(HttpStatusCode.OK, """{"role":"SuperAdmin","mustChangePassword":false}""")
                : throw new HttpRequestException("detalle privado"));
        var (result, _, error) = await Run(handler);
        Assert.Equal(1, result);
        Assert.Contains("antes de volver a intentar", error);
        Assert.DoesNotContain("detalle privado", error);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task AcceptedWithMalformedBody_StillReportsAcceptanceWithoutRetry()
    {
        var handler = new Handler(request => request.Method == HttpMethod.Delete ? Reply(HttpStatusCode.NoContent, "") :
            request.RequestUri!.AbsolutePath.EndsWith("session", StringComparison.Ordinal)
                ? Reply(HttpStatusCode.OK, """{"role":"SuperAdmin","mustChangePassword":false}""")
                : Reply(HttpStatusCode.Accepted, "not-json"));
        var (result, output, _) = await Run(handler);
        Assert.Equal(0, result);
        Assert.Contains("aceptada", output);
        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task LogoutFailure_WarnsWithoutMisreportingAcceptedExecution()
    {
        var handler = new Handler(request => request.Method == HttpMethod.Delete ? Reply(HttpStatusCode.ServiceUnavailable, "detalle privado") :
            request.RequestUri!.AbsolutePath.EndsWith("session", StringComparison.Ordinal)
                ? Reply(HttpStatusCode.OK, """{"role":"SuperAdmin","mustChangePassword":false}""")
                : Reply(HttpStatusCode.Accepted, "{}"));
        var (result, output, error) = await Run(handler);
        Assert.Equal(0, result);
        Assert.Contains("aceptada", output);
        Assert.Contains("cerrar la sesión", error);
        Assert.DoesNotContain("detalle privado", error);
    }

    [Fact]
    public async Task UnexpectedArguments_DoNotRun() => Assert.Equal(1, await Program.Main(["unexpected"]));

    private static async Task<(int, string, string)> Run(Handler handler)
    {
        Assert.True(WorkerSettings.TryRead(WorkerSettingsTests.Value, out var settings));
        using var client = new HttpClient(handler) { BaseAddress = settings!.ApiUrl };
        using var output = new StringWriter();
        using var error = new StringWriter();
        var result = await new WorkerRunner(client, settings, output, error).RunAsync(default);
        return (result, output.ToString(), error.ToString());
    }

    private static HttpResponseMessage Reply(HttpStatusCode status, string content) => new(status) { Content = new StringContent(content) };

    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];
        public List<string?> Origins { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
            Origins.Add(request.Headers.TryGetValues("Origin", out var values) ? values.Single() : null);
            return Task.FromResult(reply(request));
        }
    }
}

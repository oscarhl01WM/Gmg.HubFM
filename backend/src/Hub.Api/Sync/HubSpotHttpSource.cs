using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

using Hub.Business.Sync.HubSpot;

namespace Hub.Api.Sync;

/// <summary>Consultas CRM de solo lectura; no conserva ni publica respuestas de HubSpot.</summary>
public sealed class HubSpotHttpSource(HttpClient client, string pipelineId) : IHubSpotSource
{
    private const string DealsPath = "/crm/objects/2026-09/deals";
    private static readonly JsonSerializerOptions JsonOptions = new() { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };
    public string PipelineId { get; } = HubSpotPipelineId.Require(pipelineId);

    public async Task<Page<DealRecord>> ReadDealsAsync(bool archived, string? cursor, CancellationToken cancellationToken)
    {
        if (!archived)
        {
            var body = new
            {
                filterGroups = new[] { new { filters = new[] { new { propertyName = "pipeline", @operator = "EQ", value = PipelineId } } } },
                properties = new[] { "pipeline", "estado" },
                limit = 100,
                after = cursor
            };
            using var document = await SendAsync(HttpMethod.Post, $"{DealsPath}/search", body, cancellationToken);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("total", out var total) ||
                total.ValueKind != JsonValueKind.Number || !total.TryGetInt32(out var count) || count < 0)
                throw InvalidResponse();
            // La búsqueda no permite paginar más de 10.000 resultados: no declarar completa esa lectura.
            if (count >= 10000) throw new HubSpotSourceException(HubSpotFailure.SearchLimit);
            var deals = Results(root).Select(ReadDeal).ToArray();
            return new Page<DealRecord>(deals, Next(root));
        }

        // Los archivados están fuera del alcance y no se consultan, incluso si otro llamador los solicita.
        throw new ArgumentException("La lectura de negocios archivados no está habilitada.", nameof(archived));
    }

    public async Task<Page<string>> ReadContactIdsAsync(string dealId, string? cursor, CancellationToken cancellationToken)
    {
        var path = $"{DealsPath}/{EscapeId(dealId)}/associations/contacts?limit=100{After(cursor)}";
        using var document = await SendAsync(HttpMethod.Get, path, null, cancellationToken);
        return new Page<string>(Results(document.RootElement).Select(item => RequiredId(item, "toObjectId")).ToArray(),
            Next(document.RootElement));
    }

    private async Task<JsonDocument> SendAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            if (body is not null) request.Content = JsonContent.Create(body, options: JsonOptions);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500)
            {
                var retry = response.Headers.RetryAfter?.Delta ??
                    (response.Headers.RetryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : (TimeSpan?)null);
                if (retry < TimeSpan.Zero) retry = TimeSpan.Zero;
                throw new HubSpotTransientException(retry,
                    response.StatusCode == HttpStatusCode.TooManyRequests ? HubSpotFailure.RateLimited : HubSpotFailure.Unavailable);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized) throw new HubSpotSourceException(HubSpotFailure.Unauthorized);
            if (response.StatusCode == HttpStatusCode.Forbidden) throw new HubSpotSourceException(HubSpotFailure.Forbidden);
            if (!response.IsSuccessStatusCode) throw new HubSpotSourceException(HubSpotFailure.Unavailable);
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (OperationCanceledException) { throw new HubSpotTransientException(failure: HubSpotFailure.Network); }
        catch (HttpRequestException) { throw new HubSpotTransientException(failure: HubSpotFailure.Network); }
        catch (IOException) { throw new HubSpotTransientException(failure: HubSpotFailure.Network); }
        catch (JsonException) { throw InvalidResponse(); }
    }

    private static IEnumerable<JsonElement> Results(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("results", out var items) || items.ValueKind != JsonValueKind.Array)
            throw InvalidResponse();
        return items.EnumerateArray();
    }

    private static DealRecord ReadDeal(JsonElement item)
    {
        var id = RequiredId(item, "id");
        var properties = Properties(item);
        return new DealRecord(id, OptionalString(properties, "pipeline"), OptionalString(properties, "estado"));
    }

    private static JsonElement Properties(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object)
            throw InvalidResponse();
        return properties;
    }

    private static string? OptionalString(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String) throw InvalidResponse();
        return value.GetString();
    }

    private static string RequiredId(JsonElement item, string name)
    {
        if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty(name, out var value)) throw InvalidResponse();
        var id = value.ValueKind == JsonValueKind.String ? value.GetString() :
            value.ValueKind == JsonValueKind.Number ? value.GetRawText() : null;
        if (string.IsNullOrWhiteSpace(id) || (value.ValueKind == JsonValueKind.Number && !id.All(char.IsAsciiDigit))) throw InvalidResponse();
        return id;
    }

    private static string? Next(JsonElement root)
    {
        if (!root.TryGetProperty("paging", out var paging)) return null;
        if (paging.ValueKind != JsonValueKind.Object) throw InvalidResponse();
        if (!paging.TryGetProperty("next", out var next)) return null;
        if (next.ValueKind != JsonValueKind.Object) throw InvalidResponse();
        return RequiredId(next, "after");
    }

    private static string EscapeId(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value is "." or ".." || value.Any(char.IsControl)) throw InvalidResponse();
        return Uri.EscapeDataString(value);
    }

    private static string After(string? cursor) => cursor is null ? "" : $"&after={Uri.EscapeDataString(cursor)}";
    private static HubSpotSourceException InvalidResponse() => new(HubSpotFailure.InvalidResponse);
}

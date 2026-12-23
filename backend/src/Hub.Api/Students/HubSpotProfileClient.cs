using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Hub.Business.Students;

namespace Hub.Api.Students;

/// <summary>Adaptador de lectura; la composición y las credenciales requieren aprobación y configuración por host.</summary>
public sealed class HubSpotProfileClient(HttpClient client, Func<TimeSpan, CancellationToken, Task>? delay = null,
    string? pipelineId = null) : IStudentProfileReader, IStudentStateReader
{
    private readonly Func<TimeSpan, CancellationToken, Task> delay = delay ?? Task.Delay;

    public async Task<IReadOnlyDictionary<string, string?>> ReadStatesAsync(IReadOnlyList<string> hubspotDealIds,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pipelineId)) throw Unavailable();
        var result = new Dictionary<string, string?>(StringComparer.Ordinal);
        try
        {
            foreach (var chunk in hubspotDealIds.Distinct(StringComparer.Ordinal).Chunk(100))
            {
                foreach (var id in chunk) _ = EscapeId(id);
                using var response = await SendWithRetryAsync(() => new HttpRequestMessage(HttpMethod.Post, "/crm/v3/objects/deals/batch/read")
                {
                    Content = JsonContent.Create(new { properties = new[] { "estado", "pipeline" }, inputs = chunk.Select(id => new { id }) })
                }, cancellationToken);
                if (!response.IsSuccessStatusCode) throw Unavailable();
                using var document = await ParseAsync(response, cancellationToken);
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("results", out var items) || items.ValueKind != JsonValueKind.Array)
                    throw Unavailable();
                if (root.TryGetProperty("status", out var status) && (status.ValueKind != JsonValueKind.String || status.GetString() != "COMPLETE"))
                    throw Unavailable();
                var requested = chunk.ToHashSet(StringComparer.Ordinal);
                foreach (var item in items.EnumerateArray())
                {
                    if (!item.TryGetProperty("id", out var idValue) || idValue.ValueKind != JsonValueKind.String ||
                        idValue.GetString() is not { } id || !requested.Contains(id) || result.ContainsKey(id)) throw Unavailable();
                    var properties = RequiredProperties(item);
                    result.Add(id, !IsArchived(item) && string.Equals(ReadProperty(properties, "pipeline"), pipelineId, StringComparison.Ordinal)
                        ? ReadProperty(properties, "estado") : null);
                }
                // Una respuesta parcial puede representar archivados o errores: verificar cada faltante por separado.
                foreach (var id in chunk.Where(id => !result.ContainsKey(id)))
                    result.Add(id, await ReadStateAsync(id, cancellationToken));
            }
            return result;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { throw Unavailable(); }
        catch (Exception error) when (error is HttpRequestException or IOException) { throw Unavailable(); }
    }

    public async Task<string?> ReadStateAsync(string hubspotDealId, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pipelineId)) throw Unavailable();
        try
        {
            using var response = await GetWithRetryAsync($"/crm/v3/objects/deals/{EscapeId(hubspotDealId)}?properties=estado,pipeline", cancellationToken);
            // Los negocios archivados o eliminados no aparecen en la lista.
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (!response.IsSuccessStatusCode) throw Unavailable();
            using var document = await ParseAsync(response, cancellationToken);
            VerifyId(document.RootElement, hubspotDealId);
            if (IsArchived(document.RootElement)) return null;
            var properties = RequiredProperties(document.RootElement);
            if (!string.Equals(ReadProperty(properties, "pipeline"), pipelineId, StringComparison.Ordinal)) return null;
            return ReadProperty(properties, "estado");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { throw Unavailable(); }
        catch (Exception error) when (error is HttpRequestException or IOException) { throw Unavailable(); }
    }

    public Task<StudentProfile> ReadDirectoryAsync(string hubspotDealId, string hubspotContactId,
        CancellationToken cancellationToken) => ReadProfileAsync(hubspotDealId, hubspotContactId, false, cancellationToken);

    public Task<StudentProfile> ReadAsync(string hubspotDealId, string hubspotContactId,
        CancellationToken cancellationToken) => ReadProfileAsync(hubspotDealId, hubspotContactId, true, cancellationToken);

    private async Task<StudentProfile> ReadProfileAsync(string hubspotDealId, string hubspotContactId,
        bool includeContactDetails, CancellationToken cancellationToken)
    {
        try
        {
            return await ReadCoreAsync(hubspotDealId, hubspotContactId, includeContactDetails, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw Unavailable();
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            throw Unavailable();
        }
    }

    private async Task<StudentProfile> ReadCoreAsync(string hubspotDealId, string hubspotContactId,
        bool includeContactDetails, CancellationToken cancellationToken)
    {
        var dealId = EscapeId(hubspotDealId);
        var contactId = EscapeId(hubspotContactId);
        var contactFields = includeContactDetails ? "firstname,lastname,cedula,email,telefono_celular" : "firstname,lastname,cedula";
        using var contact = await GetObjectAsync($"/crm/v3/objects/contacts/{contactId}?properties={contactFields}", cancellationToken);
        using var deal = await GetObjectAsync($"/crm/v3/objects/deals/{dealId}?properties=especialidad_tecnico,especialidad,coordinador_a_cargo", cancellationToken);
        VerifyId(contact.RootElement, hubspotContactId);
        VerifyId(deal.RootElement, hubspotDealId);
        var contactProperties = RequiredProperties(contact.RootElement);
        var dealProperties = RequiredProperties(deal.RootElement);
        var firstName = ReadProperty(contactProperties, "firstname");
        var lastName = ReadProperty(contactProperties, "lastname");
        var identification = ReadProperty(contactProperties, "cedula");
        var email = includeContactDetails ? ReadProperty(contactProperties, "email") : null;
        var phone = includeContactDetails ? ReadProperty(contactProperties, "telefono_celular") : null;
        var specialty = ReadProperty(dealProperties, "especialidad_tecnico");
        if (string.IsNullOrWhiteSpace(specialty)) specialty = ReadProperty(dealProperties, "especialidad");
        var ownerId = ReadProperty(dealProperties, "coordinador_a_cargo");

        if (string.IsNullOrWhiteSpace(ownerId))
            return new(firstName, lastName, identification, email, phone, specialty, null, null);
        using var ownerResponse = await GetWithRetryAsync($"/crm/v3/owners/{EscapeId(ownerId)}", cancellationToken);
        if (ownerResponse.StatusCode == HttpStatusCode.NotFound)
            return new(firstName, lastName, identification, email, phone, specialty, null, null, CoordinatorId: ownerId);
        if (!ownerResponse.IsSuccessStatusCode) throw Unavailable();
        using var owner = await ParseAsync(ownerResponse, cancellationToken);
        var root = owner.RootElement;
        VerifyId(root, ownerId);

        var coordinatorEmail = ReadOptionalString(root, "email");
        bool? active = null;
        if (root.TryGetProperty("archived", out var archived))
        {
            if (archived.ValueKind == JsonValueKind.True) active = false;
            else if (archived.ValueKind == JsonValueKind.False && root.TryGetProperty("userId", out var userId) &&
                (userId.ValueKind == JsonValueKind.Number ||
                 (userId.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(userId.GetString())))) active = true;
        }

        var first = ReadOptionalString(root, "firstName");
        var last = ReadOptionalString(root, "lastName");
        var name = string.Join(" ", new[] { first?.Trim(), last?.Trim() }.Where(part => !string.IsNullOrWhiteSpace(part)));
        return new(firstName, lastName, identification, email, phone, specialty, coordinatorEmail, active,
            string.IsNullOrEmpty(name) ? null : name, ownerId);
    }

    private async Task<JsonDocument> GetObjectAsync(string path, CancellationToken cancellationToken)
    {
        using var response = await GetWithRetryAsync(path, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            using var archived = await GetWithRetryAsync($"{path}&archived=true", cancellationToken);
            if (!archived.IsSuccessStatusCode) throw Unavailable();
            return await ParseAsync(archived, cancellationToken);
        }

        if (!response.IsSuccessStatusCode) throw Unavailable();
        return await ParseAsync(response, cancellationToken);
    }

    private Task<HttpResponseMessage> GetWithRetryAsync(string path, CancellationToken cancellationToken) =>
        SendWithRetryAsync(() => new HttpRequestMessage(HttpMethod.Get, path), cancellationToken);

    private async Task<HttpResponseMessage> SendWithRetryAsync(Func<HttpRequestMessage> createRequest, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var request = createRequest();
            var response = await client.SendAsync(request, cancellationToken);
            var transient = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
            if (!transient || attempt >= 3) return response;

            var retryAfter = response.Headers.RetryAfter?.Delta ??
                (response.Headers.RetryAfter?.Date is { } date ? date - DateTimeOffset.UtcNow : TimeSpan.FromMilliseconds(250 * attempt));
            if (retryAfter > TimeSpan.FromSeconds(30)) return response;
            if (retryAfter < TimeSpan.Zero) retryAfter = TimeSpan.Zero;
            response.Dispose();
            await delay(retryAfter, cancellationToken);
        }
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        }
        catch (JsonException)
        {
            throw Unavailable();
        }
    }

    private static JsonElement RequiredProperties(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("properties", out var properties) ||
            properties.ValueKind != JsonValueKind.Object) throw Unavailable();
        return properties;
    }

    private static bool IsArchived(JsonElement root)
    {
        if (!root.TryGetProperty("archived", out var archived)) return false;
        return archived.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw Unavailable()
        };
    }

    private static void VerifyId(JsonElement root, string expected)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("id", out var id) ||
            id.ValueKind != JsonValueKind.String || !string.Equals(id.GetString(), expected, StringComparison.Ordinal))
            throw Unavailable();
    }

    private static string? ReadProperty(JsonElement properties, string name)
    {
        if (!properties.TryGetProperty(name, out var value)) throw Unavailable();
        if (value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String) throw Unavailable();
        return value.GetString();
    }

    private static string? ReadOptionalString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var value) || value.ValueKind == JsonValueKind.Null) return null;
        if (value.ValueKind != JsonValueKind.String) throw Unavailable();
        return value.GetString();
    }

    private static string EscapeId(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        if (value is "." or ".." || value.Any(char.IsControl)) throw Unavailable();
        return Uri.EscapeDataString(value);
    }

    private static InvalidOperationException Unavailable() => new("No fue posible consultar el perfil de HubSpot.");
}

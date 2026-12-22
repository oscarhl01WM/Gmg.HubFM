using System.Net;
using System.Text.Json;
using Hub.Business.Students;

namespace Hub.Api.Students;

/// <summary>Adaptador de lectura; la composición y las credenciales requieren aprobación y configuración por host.</summary>
public sealed class HubSpotProfileClient(HttpClient client, Func<TimeSpan, CancellationToken, Task>? delay = null) : IStudentProfileReader
{
    private readonly Func<TimeSpan, CancellationToken, Task> delay = delay ?? Task.Delay;

    public async Task<StudentProfile> ReadAsync(string hubspotDealId, string hubspotContactId,
        CancellationToken cancellationToken)
    {
        try
        {
            return await ReadCoreAsync(hubspotDealId, hubspotContactId, cancellationToken);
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
        CancellationToken cancellationToken)
    {
        var dealId = EscapeId(hubspotDealId);
        var contactId = EscapeId(hubspotContactId);
        using var contact = await GetObjectAsync($"/crm/v3/objects/contacts/{contactId}?properties=firstname,cedula", cancellationToken);
        using var deal = await GetObjectAsync($"/crm/v3/objects/deals/{dealId}?properties=especialidad,coordinador_a_cargo", cancellationToken);
        VerifyId(contact.RootElement, hubspotContactId);
        VerifyId(deal.RootElement, hubspotDealId);
        var contactProperties = RequiredProperties(contact.RootElement);
        var dealProperties = RequiredProperties(deal.RootElement);
        var firstName = ReadProperty(contactProperties, "firstname");
        var identification = ReadProperty(contactProperties, "cedula");
        var specialty = ReadProperty(dealProperties, "especialidad");
        var ownerId = ReadProperty(dealProperties, "coordinador_a_cargo");

        if (string.IsNullOrWhiteSpace(ownerId)) return new(firstName, identification, specialty, null, null);
        using var ownerResponse = await GetWithRetryAsync($"/crm/v3/owners/{EscapeId(ownerId)}", cancellationToken);
        if (ownerResponse.StatusCode == HttpStatusCode.NotFound) return new(firstName, identification, specialty, null, null);
        if (!ownerResponse.IsSuccessStatusCode) throw Unavailable();
        using var owner = await ParseAsync(ownerResponse, cancellationToken);
        var root = owner.RootElement;
        VerifyId(root, ownerId);

        var email = ReadOptionalString(root, "email");
        bool? active = null;
        if (root.TryGetProperty("archived", out var archived))
        {
            if (archived.ValueKind == JsonValueKind.True) active = false;
            else if (archived.ValueKind == JsonValueKind.False && root.TryGetProperty("userId", out var userId) &&
                (userId.ValueKind == JsonValueKind.Number ||
                 (userId.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(userId.GetString())))) active = true;
        }

        return new(firstName, identification, specialty, email, active);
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

    private async Task<HttpResponseMessage> GetWithRetryAsync(string path, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await client.GetAsync(path, cancellationToken);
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

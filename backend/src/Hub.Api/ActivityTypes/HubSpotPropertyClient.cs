using System.Net;
using System.Text.Json;
using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;

namespace Hub.Api.ActivityTypes;

/// <summary>Lectura de metadatos; las opciones externas no se interpretan sin confirmación.</summary>
public sealed class HubSpotPropertyClient(HttpClient client, Func<TimeSpan, CancellationToken, Task>? delay = null)
    : IActivityTypePropertyReader
{
    private readonly Func<TimeSpan, CancellationToken, Task> delay = delay ?? Task.Delay;

    public async Task<PropertyLookupResult> FindAsync(string internalName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(internalName)) return new(PropertyLookupStatus.InvalidInput, null);
        var requested = internalName.Trim();
        if (requested is "." or "..") return new(PropertyLookupStatus.InvalidInput, null);

        try
        {
            using var response = await GetWithRetryAsync($"/crm/v3/properties/deals/{Uri.EscapeDataString(requested)}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return new(PropertyLookupStatus.NotFound, null);
            if (!response.IsSuccessStatusCode) return new(PropertyLookupStatus.Unavailable, null);
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return Parse(document.RootElement, requested);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (JsonException) { return new(PropertyLookupStatus.InvalidResponse, null); }
        catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException)
        {
            return new(PropertyLookupStatus.Unavailable, null);
        }
    }

    private async Task<HttpResponseMessage> GetWithRetryAsync(string path, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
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

    private static PropertyLookupResult Parse(JsonElement root, string requested)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !TryReadString(root, "name", out var name) ||
            !TryReadString(root, "label", out var label) ||
            !TryReadString(root, "type", out var type) ||
            !TryReadString(root, "fieldType", out var fieldType))
            return new(PropertyLookupStatus.InvalidResponse, null);

        // La identidad confirmada para TIP-01 distingue diferencias distintas de mayúsculas.
        if (!string.Equals(name, requested, StringComparison.OrdinalIgnoreCase))
            return new(PropertyLookupStatus.InvalidResponse, null);

        var propertyType = (type, fieldType) switch
        {
            ("enumeration", "checkbox") => "multiSelect",
            ("enumeration", "select" or "radio") => "select",
            ("string", "text") => "text",
            ("string", "textarea") => "textarea",
            ("string", "phonenumber") => "phoneNumber",
            _ => null
        };
        if (propertyType is null) return new(PropertyLookupStatus.Unsupported, null);
        IReadOnlyList<ActivityOption>? options = null;
        if (propertyType is "select" or "multiSelect")
        {
            // Las fuentes externas o no identificadas están fuera del alcance confirmado.
            if (!root.TryGetProperty("externalOptions", out var external) || external.ValueKind != JsonValueKind.False ||
                !root.TryGetProperty("options", out var values) || values.ValueKind != JsonValueKind.Array)
                return new(PropertyLookupStatus.InvalidResponse, null);
            var result = new List<ActivityOption>();
            var seenValues = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in values.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.Object ||
                    !TryReadOptionString(entry, "value", out var value) ||
                    !TryReadOptionString(entry, "label", out var optionLabel) ||
                    !entry.TryGetProperty("hidden", out var hidden) ||
                    hidden.ValueKind is not (JsonValueKind.True or JsonValueKind.False) || !seenValues.Add(value))
                    return new(PropertyLookupStatus.InvalidResponse, null);
                result.Add(new ActivityOption(value, optionLabel, hidden.GetBoolean()));
            }
            options = result;
        }
        return new(PropertyLookupStatus.Found, new(name, label, propertyType, options));
    }

    private static bool TryReadOptionString(JsonElement root, string key, out string value)
    {
        value = "";
        if (!root.TryGetProperty(key, out var element) || element.ValueKind != JsonValueKind.String) return false;
        value = element.GetString()!;
        return true;
    }

    private static bool TryReadString(JsonElement root, string key, out string value)
    {
        value = "";
        if (!root.TryGetProperty(key, out var element) || element.ValueKind != JsonValueKind.String) return false;
        var text = element.GetString();
        if (string.IsNullOrWhiteSpace(text)) return false;
        value = text;
        return true;
    }
}

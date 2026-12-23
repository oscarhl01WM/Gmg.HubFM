using System.Text.Json;
using Hub.Business.Students;

namespace Hub.Api.Students;

/// <summary>Resuelve la cuenta autenticada a un owner de HubSpot; nunca expone IDs al cliente web.</summary>
public sealed class HubSpotOwnerLookupClient(HttpClient client) : IStudentOwnerLookup
{
    public async Task<StudentOwner?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        try
        {
            using var response = await client.GetAsync(
                $"/crm/v3/owners?email={Uri.EscapeDataString(email.Trim())}", cancellationToken);
            if (!response.IsSuccessStatusCode) throw Unavailable();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("results", out var results)
                || results.ValueKind != JsonValueKind.Array)
                throw Unavailable();

            if (results.GetArrayLength() == 0) return null;
            if (results.GetArrayLength() != 1) throw Unavailable();

            var owner = results[0];
            var id = ReadRequiredString(owner, "id");
            var ownerEmail = ReadRequiredString(owner, "email");
            if (!string.Equals(ownerEmail, email.Trim(), StringComparison.OrdinalIgnoreCase)) throw Unavailable();

            var firstName = ReadOptionalString(owner, "firstName")?.Trim();
            var lastName = ReadOptionalString(owner, "lastName")?.Trim();
            var name = string.Join(" ", new[] { firstName, lastName }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
            return new StudentOwner(id, string.IsNullOrEmpty(name) ? null : name, ownerEmail);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error) when (error is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            throw Unavailable();
        }
    }

    private static string ReadRequiredString(JsonElement root, string name)
    {
        var value = ReadOptionalString(root, name);
        return string.IsNullOrWhiteSpace(value) ? throw Unavailable() : value;
    }

    private static string? ReadOptionalString(JsonElement root, string name)
    {
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty(name, out var value)
            || value.ValueKind == JsonValueKind.Null)
            return null;
        if (value.ValueKind != JsonValueKind.String) throw Unavailable();
        return value.GetString();
    }

    private static InvalidOperationException Unavailable() =>
        new("No fue posible resolver la coordinación de la cuenta autenticada.");
}

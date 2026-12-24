using System.Text.Json;
using System.Text.Json.Nodes;
using Hub.Models.ActivityTypes;

namespace Hub.Business.ActivityTypes;

public sealed record ActivityTypeSyncError(string InternalName, string Code, string Message);
public sealed record ActivityTypeSyncResult(string Status, int Total, int Updated, int Unchanged, int Failed,
    IReadOnlyList<ActivityTypeSyncError> Errors);

/// <summary>Sincroniza cada referencia de forma independiente conservando los cambios previos.</summary>
public sealed class SynchronizeActivityTypesService(IActivityTypePropertyReader reader, IActivityTypeRepository repository)
{
    public async Task<ActivityTypeSyncResult> SynchronizeAsync(CancellationToken cancellationToken)
    {
        var updated = 0;
        var unchanged = 0;
        var errors = new List<ActivityTypeSyncError>();
        var references = new List<Reference>();
        foreach (var type in await repository.ListAsync(cancellationToken))
        {
            references.Add(new(type.Id, type.InternalName, null));
            try
            {
                var properties = ParseProperties(type.SpecialProperties);
                var specialReferences = new List<Reference>();
                foreach (var property in properties)
                {
                    if (property is not JsonObject item) throw new JsonException();
                    var isLocal = item["isLocal"]?.GetValue<bool>() ?? throw new JsonException();
                    if (isLocal) continue;
                    var id = item["id"]?.GetValue<Guid>() ?? throw new JsonException();
                    var name = item["internalName"]?.GetValue<string>();
                    if (id == Guid.Empty || string.IsNullOrWhiteSpace(name)) throw new JsonException();
                    specialReferences.Add(new(type.Id, name, id));
                }
                references.AddRange(specialReferences);
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or FormatException)
            {
                errors.Add(new(type.InternalName, "invalid_configuration", "La configuración guardada no es válida."));
            }
        }

        foreach (var reference in references)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var lookup = await reader.FindAsync(reference.InternalName, cancellationToken);
            if (lookup.Status != PropertyLookupStatus.Found || lookup.Property is null)
            {
                errors.Add(ToLookupError(reference.InternalName, lookup.Status));
                continue;
            }
            var outcome = await ApplyAsync(reference, lookup.Property, cancellationToken);
            if (outcome == "updated") updated++;
            else if (outcome == "unchanged") unchanged++;
            else errors.Add(new(reference.InternalName, outcome, outcome switch
            {
                "type_changed" => "El tipo de la propiedad cambió.",
                "duplicate_type" => "El nombre actualizado ya está en uso.",
                "conflict" => "No se pudo guardar por cambios simultáneos.",
                _ => "La configuración de la propiedad no es válida."
            }));
        }

        var total = updated + unchanged + errors.Count;
        var status = total == 0 ? "empty" : errors.Count == 0 ? "completed" :
            updated + unchanged == 0 ? "failed" : "partial";
        return new(status, total, updated, unchanged, errors.Count, errors);
    }

    private static ActivityTypeSyncError ToLookupError(string internalName, PropertyLookupStatus status) => status switch
    {
        PropertyLookupStatus.Unsupported => new(internalName, "unsupported_type", "El tipo de propiedad no está soportado."),
        PropertyLookupStatus.NotFound => new(internalName, "property_not_found", "No se encontró la propiedad en HubSpot."),
        PropertyLookupStatus.Unavailable => new(internalName, "hubspot_unavailable", "No se pudo consultar la propiedad."),
        PropertyLookupStatus.InvalidInput => new(internalName, "invalid_configuration", "El nombre interno de la propiedad no es válido."),
        _ => new(internalName, "invalid_response", "La respuesta de HubSpot no es válida.")
    };

    private async Task<string> ApplyAsync(Reference reference, HubSpotPropertyMetadata metadata, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var type = await repository.FindByIdAsync(reference.TypeId, cancellationToken);
            if (type is null) return "invalid_configuration";
            try
            {
                var changed = reference.SpecialId is null
                    ? UpdateMain(type, metadata)
                    : UpdateSpecial(type, reference.SpecialId.Value, metadata);
                if (!changed.HasValue) return "type_changed";
                if (!changed.Value) return "unchanged";
                var outcome = await repository.UpdateAsync(type, type.Version.ToArray(), cancellationToken);
                if (outcome == ActivityTypeWriteResult.Saved) return "updated";
                if (outcome == ActivityTypeWriteResult.DuplicateType) return "duplicate_type";
                if (outcome != ActivityTypeWriteResult.VersionConflict) return "invalid_configuration";
            }
            catch (Exception error) when (error is JsonException or InvalidOperationException or ArgumentException or FormatException)
            {
                return "invalid_configuration";
            }
        }
        return "conflict";
    }

    private static bool? UpdateMain(ActivityType type, HubSpotPropertyMetadata metadata)
    {
        if (string.IsNullOrWhiteSpace(metadata.Name) ||
            !string.Equals(type.InternalName, metadata.InternalName, StringComparison.OrdinalIgnoreCase)) throw new JsonException();
        if (type.PropertyType != metadata.PropertyType) return null;
        if (type.Name == metadata.Name) return false;
        type.UpdateName(metadata.Name);
        return true;
    }

    private static bool? UpdateSpecial(ActivityType type, Guid id, HubSpotPropertyMetadata metadata)
    {
        var properties = ParseProperties(type.SpecialProperties);
        var item = properties.OfType<JsonObject>().SingleOrDefault(property => property["id"]?.GetValue<Guid>() == id)
            ?? throw new JsonException();
        if (item["isLocal"]?.GetValue<bool>() != false) throw new JsonException();
        if (string.IsNullOrWhiteSpace(metadata.Name) ||
            !string.Equals(item["internalName"]?.GetValue<string>(), metadata.InternalName, StringComparison.OrdinalIgnoreCase))
            throw new JsonException();
        if (item["propertyType"]?.GetValue<string>() != metadata.PropertyType) return null;
        var before = item.DeepClone();
        item["name"] = metadata.Name;
        if (metadata.PropertyType is "select" or "multiSelect")
            MergeOptions(item, metadata.Options ?? throw new JsonException());
        if (JsonNode.DeepEquals(before, item)) return false;
        type.UpdateSpecialProperties(properties.ToJsonString());
        return true;
    }

    private static void MergeOptions(JsonObject property, IReadOnlyList<ActivityOption> incoming)
    {
        var options = property["options"] as JsonArray ?? throw new JsonException();
        var remote = new Dictionary<string, ActivityOption>(StringComparer.Ordinal);
        foreach (var option in incoming)
            if (!remote.TryAdd(option.Value, option)) throw new JsonException();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var node in options)
        {
            if (node is not JsonObject item) throw new JsonException();
            var value = item["value"]?.GetValue<string>() ?? throw new JsonException();
            if (!seen.Add(value) || item["hidden"]?.GetValue<bool>() is null || item["label"]?.GetValue<string>() is null)
                throw new JsonException();
            if (remote.TryGetValue(value, out var found)) { item["label"] = found.Label; item["hidden"] = found.Hidden; }
            else item["hidden"] = true;
        }
        foreach (var option in incoming)
            if (seen.Add(option.Value)) options.Add(new JsonObject { ["value"] = option.Value, ["label"] = option.Label, ["hidden"] = option.Hidden });
    }

    private static JsonArray ParseProperties(string json) => JsonNode.Parse(json) as JsonArray ?? throw new JsonException();
    private sealed record Reference(Guid TypeId, string InternalName, Guid? SpecialId);
}

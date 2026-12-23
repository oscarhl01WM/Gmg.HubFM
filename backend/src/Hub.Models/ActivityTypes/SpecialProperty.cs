using System.Text.Json.Serialization;

namespace Hub.Models.ActivityTypes;

/// <summary>Propiedad especial serializada en la configuración local del tipo.</summary>
public sealed record SpecialProperty(
    [property: JsonPropertyName("id")] Guid Id,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("propertyType")] string PropertyType,
    [property: JsonPropertyName("isLocal")] bool IsLocal,
    [property: JsonPropertyName("isRequiredForCompletion")] bool IsRequiredForCompletion,
    [property: JsonPropertyName("internalName")] string? InternalName,
    [property: JsonPropertyName("options")] IReadOnlyList<ActivityOption>? Options);

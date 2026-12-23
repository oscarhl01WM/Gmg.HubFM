using System.Text.Json.Serialization;

namespace Hub.Models.ActivityTypes;

/// <summary>Opción de HubSpot conservada por valor interno y con su marca de visibilidad.</summary>
public sealed record ActivityOption(
    [property: JsonPropertyName("value")] string Value,
    [property: JsonPropertyName("label")] string Label,
    [property: JsonPropertyName("hidden")] bool Hidden);

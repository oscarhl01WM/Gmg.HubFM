using System.Text.Json;

namespace Hub.Models.ActivityTypes;

/// <summary>Configuración local de un tipo basada en una propiedad de negocio de HubSpot.</summary>
public sealed class ActivityType
{
    // La clave cabe en un índice único de SQL Server con Unicode.
    public const int MaxNormalizedNameLength = 450;
    private static readonly HashSet<string> SupportedPropertyTypes =
        ["multiSelect", "select", "text", "textarea", "phoneNumber"];

    private ActivityType() { }

    public ActivityType(Guid id, string name, string internalName, string propertyType,
        IReadOnlyList<SpecialProperty>? specialProperties = null)
    {
        if (id == Guid.Empty) throw new ArgumentException("El identificador es obligatorio.", nameof(id));
        var normalizedName = NormalizeName(name);
        var normalizedInternalName = NormalizeName(internalName);
        if (!IsSupportedPropertyType(propertyType))
            throw new ArgumentException("El tipo de propiedad no está soportado.", nameof(propertyType));

        Id = id;
        Name = name;
        InternalName = internalName;
        PropertyType = propertyType;
        NormalizedName = normalizedName;
        NormalizedInternalName = normalizedInternalName;
        if (specialProperties is { Count: > 0 }) SpecialProperties = JsonSerializer.Serialize(specialProperties);
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string InternalName { get; private set; } = null!;
    public string PropertyType { get; private set; } = null!;
    public string NormalizedName { get; private set; } = null!;
    public string NormalizedInternalName { get; private set; } = null!;
    public string SpecialProperties { get; private set; } = "[]";
    public byte[] Version { get; private set; } = [];

    /// <summary>Actualiza el nombre visible y su clave para sincronizar metadatos.</summary>
    public void UpdateName(string name)
    {
        NormalizedName = NormalizeName(name);
        Name = name;
    }

    /// <summary>Reemplaza el JSON después de preservar las propiedades no modificadas.</summary>
    public void UpdateSpecialProperties(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new ArgumentException("La configuración de propiedades debe ser una lista JSON.", nameof(json));
        SpecialProperties = json;
    }

    /// <summary>Solo los tipos acordados pueden configurar un tipo de actividad.</summary>
    public static bool IsSupportedPropertyType(string? propertyType) =>
        propertyType is not null && SupportedPropertyTypes.Contains(propertyType);

    /// <summary>La clave conserva acentos y espacios interiores; SQL debe verificar la misma igualdad.</summary>
    public static string NormalizeName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > MaxNormalizedNameLength)
            throw new ArgumentException("El nombre supera el tamaño permitido.", nameof(value));
        return normalized;
    }
}

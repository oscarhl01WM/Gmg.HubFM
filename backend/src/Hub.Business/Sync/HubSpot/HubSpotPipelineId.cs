namespace Hub.Business.Sync.HubSpot;

/// <summary>Valida el identificador como cadena opaca sin modificar su valor.</summary>
public static class HubSpotPipelineId
{
    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value == value.Trim() && !value.Any(char.IsControl);

    public static string Require(string? value)
    {
        if (!IsValid(value)) throw new ArgumentException("Pipeline de HubSpot no válido.", nameof(value));
        return value!;
    }
}

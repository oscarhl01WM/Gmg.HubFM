using Hub.Models.ActivityTypes;

namespace Hub.Business.ActivityTypes;

/// <summary>Opción recibida de una respuesta de metadatos verificada por el adaptador.</summary>
public sealed record RemoteActivityOption(string Value, string Label, bool Hidden);

/// <summary>Conserva los valores históricos al reconciliar opciones de una propiedad.</summary>
public static class ReconcileOptions
{
    public static IReadOnlyList<ActivityOption> Apply(IReadOnlyList<ActivityOption> previous,
        IReadOnlyList<RemoteActivityOption> incoming, bool isValid)
    {
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(incoming);
        if (!isValid) throw new InvalidOperationException("La respuesta de opciones no es válida.");

        var remoteByValue = new Dictionary<string, RemoteActivityOption>(StringComparer.Ordinal);
        foreach (var option in incoming)
        {
            if (!remoteByValue.TryAdd(option.Value, option))
                throw new ArgumentException("La lista contiene valores internos duplicados.", nameof(incoming));
        }

        var result = new List<ActivityOption>(previous.Count + incoming.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var option in previous)
        {
            if (!seen.Add(option.Value))
                throw new ArgumentException("La configuración contiene valores internos duplicados.", nameof(previous));
            result.Add(remoteByValue.TryGetValue(option.Value, out var remote)
                ? option with { Label = remote.Label, Hidden = remote.Hidden }
                : option with { Hidden = true });
        }

        foreach (var option in incoming)
        {
            if (seen.Add(option.Value)) result.Add(new ActivityOption(option.Value, option.Label, option.Hidden));
        }
        return result;
    }
}

namespace Hub.Business.Students;

public sealed record ActiveBusinessCandidate(string DealId, string ContactId, string? State);

public enum BusinessValidation
{
    Valid,
    InvalidState,
    ConflictingActiveDeal,
    IncompleteRead
}

/// <summary>Evalúa solo candidatos con asociación única; exige un universo de lectura completo.</summary>
public static class ActiveBusinessValidator
{
    public static IReadOnlyDictionary<string, BusinessValidation> Validate(
        IReadOnlyCollection<ActiveBusinessCandidate> candidates, bool readComplete)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        var result = new Dictionary<string, BusinessValidation>(StringComparer.Ordinal);
        foreach (var candidate in candidates)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(candidate.DealId);
            ArgumentException.ThrowIfNullOrWhiteSpace(candidate.ContactId);
            if (!result.TryAdd(candidate.DealId, BusinessValidation.IncompleteRead))
            {
                throw new ArgumentException("Se recibió más de una entrada para el mismo negocio.", nameof(candidates));
            }
        }

        if (!readComplete)
        {
            return result;
        }

        foreach (var group in candidates.GroupBy(candidate => candidate.ContactId, StringComparer.Ordinal))
        {
            var hasUnknownState = group.Any(candidate => !IsKnownState(candidate.State));
            var activeCount = group.Count(candidate => candidate.State == "Activo");
            foreach (var candidate in group)
            {
                result[candidate.DealId] = !IsKnownState(candidate.State)
                    ? BusinessValidation.InvalidState
                    : candidate.State == "Activo" && hasUnknownState ? BusinessValidation.IncompleteRead
                    : candidate.State == "Activo" && activeCount > 1 ? BusinessValidation.ConflictingActiveDeal
                    : BusinessValidation.Valid;
            }
        }

        return result;
    }

    private static bool IsKnownState(string? state) =>
        state is "Activo" or "Egresado" or "Excluido" or "Retiro voluntario";
}

using Hub.Business.Sync;

namespace Hub.Business.Sync.HubSpot;

/// <summary>Clasifica el conjunto completo del pipeline sin elegir entre negocios activos en conflicto.</summary>
public sealed class HubSpotEligibilityFilter : ISyncCandidateValidator
{
    public Task<IReadOnlyDictionary<string, bool>> ValidateAsync(IReadOnlyList<DealCandidate> deals,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(deals);
        cancellationToken.ThrowIfCancellationRequested();
        if (deals.Select(x => x.DealId).Distinct(StringComparer.Ordinal).Count() != deals.Count)
            throw new ArgumentException("La lectura contiene negocios repetidos.", nameof(deals));

        var byContact = new Dictionary<string, List<DealCandidate>>(StringComparer.Ordinal);
        foreach (var deal in deals)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (deal.Archived) continue;
            foreach (var contact in deal.ContactIds.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.Ordinal))
            {
                if (!byContact.TryGetValue(contact, out var linked)) byContact[contact] = linked = [];
                linked.Add(deal);
            }
        }

        var decisions = new Dictionary<string, bool>(StringComparer.Ordinal);
        foreach (var deal in deals)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var contacts = deal.ContactIds.Distinct(StringComparer.Ordinal).ToArray();
            var eligible = !deal.Archived && IsKnownState(deal.State) && contacts.Length == 1 &&
                !string.IsNullOrWhiteSpace(contacts[0]);
            if (eligible)
            {
                var linked = byContact[contacts[0]];
                eligible = deal.State != "Activo" ||
                    (linked.All(x => IsKnownState(x.State)) && linked.Count(x => x.State == "Activo") <= 1);
            }
            decisions.Add(deal.DealId, eligible);
        }

        return Task.FromResult<IReadOnlyDictionary<string, bool>>(decisions);
    }

    private static bool IsKnownState(string? state) =>
        state is "Activo" or "Egresado" or "Excluido" or "Retiro voluntario";
}

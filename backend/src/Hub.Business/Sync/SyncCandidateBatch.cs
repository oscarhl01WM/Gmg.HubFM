using Hub.Business.Sync.HubSpot;

namespace Hub.Business.Sync;

public sealed record LocalSyncItem(string DealId, string? ContactId, bool Eligible);
public sealed record LocalSyncBatch(bool IsComplete, IReadOnlyList<LocalSyncItem> Items);

public interface ILocalSyncBatchProcess
{
    bool IsAvailable { get; }
    Task<LocalSyncBatch> ReadAsync(CancellationToken cancellationToken);
}

public interface ISyncCandidateValidator
{
    Task<IReadOnlyDictionary<string, bool>> ValidateAsync(IReadOnlyList<DealCandidate> deals, CancellationToken cancellationToken);
}

/// <summary>Evalúa el conjunto completo antes de permitir cualquier cambio local.</summary>
public sealed class SyncCandidateBatchReader(IDealReader reader, ISyncCandidateValidator validator)
{
    public async Task<LocalSyncBatch> ReadAsync(CancellationToken cancellationToken)
    {
        var result = await reader.ReadAsync(Guid.NewGuid().ToString("N"), cancellationToken);
        if (!result.IsComplete) return new(false, []);
        var decisions = await validator.ValidateAsync(result.Deals, cancellationToken);
        if (decisions.Count != result.Deals.Count || result.Deals.Any(deal => !decisions.ContainsKey(deal.DealId)))
            throw new InvalidOperationException("La validación de candidatos está incompleta.");
        return new(true, result.Deals.Select(deal => new LocalSyncItem(deal.DealId,
            decisions[deal.DealId] ? deal.ContactIds.Distinct(StringComparer.Ordinal).Single() : null,
            decisions[deal.DealId])).ToArray());
    }
}

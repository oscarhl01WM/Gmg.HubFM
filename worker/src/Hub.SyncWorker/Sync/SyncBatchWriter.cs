using System.Text.Json;
using Hub.SyncWorker.HubSpot;

namespace Hub.SyncWorker.Sync;

public sealed record SyncBatchItem(string DealId, string? ContactId, bool Eligible);
public sealed record SyncBatch(bool IsComplete, IReadOnlyList<SyncBatchItem> Items);

/// <summary>Devuelve por canal privado solo las identidades necesarias para el procesamiento en la API.</summary>
public sealed class SyncBatchWriter(IDealReader reader, ISyncCandidateValidator validator)
{
    public async Task<int> WriteAsync(TextWriter output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(output);
        var result = await reader.ReadAsync(Guid.NewGuid().ToString("N"), cancellationToken);
        if (!result.IsComplete)
        {
            await output.WriteLineAsync(JsonSerializer.Serialize(new SyncBatch(false, []), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
            return 2;
        }

        var decisions = await validator.ValidateAsync(result.Deals, cancellationToken);
        if (decisions.Count != result.Deals.Count || result.Deals.Any(deal => !decisions.ContainsKey(deal.DealId)))
            throw new InvalidOperationException("La validación de candidatos está incompleta.");
        var items = result.Deals.Select(deal =>
        {
            var eligible = decisions[deal.DealId];
            var contact = eligible ? deal.ContactIds.Distinct(StringComparer.Ordinal).Single() : null;
            return new SyncBatchItem(deal.DealId, contact, eligible);
        }).ToArray();
        await output.WriteLineAsync(JsonSerializer.Serialize(new SyncBatch(true, items), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        return 0;
    }
}

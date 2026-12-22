using Hub.SyncWorker.HubSpot;

namespace Hub.SyncWorker.Sync;

public enum SyncOutcome { Created, ContactUpdated, Unchanged, Failed }
public enum SyncResultStatus { Completed, Partial, Failed }
public sealed record SyncSummary(SyncResultStatus Status, int Created, int ContactUpdated, int Unchanged, int Failed);

/// <summary>La validación debe considerar el conjunto completo antes de procesar candidatos.</summary>
public interface ISyncCandidateValidator
{
    Task<IReadOnlyDictionary<string, bool>> ValidateAsync(IReadOnlyList<DealCandidate> deals,
        CancellationToken cancellationToken);
}

/// <summary>El adaptador real a la API requiere las aprobaciones de D05.</summary>
public interface ISyncHubClient
{
    Task<SyncOutcome> ApplyAsync(string executionId, DealCandidate deal, CancellationToken cancellationToken);
    Task ReportAsync(string executionId, SyncSummary summary, CancellationToken cancellationToken);
}

/// <summary>Orquestación aislada; no configura ni inicia una integración real.</summary>
public sealed class SyncWorker(IDealReader reader, ISyncCandidateValidator validator, ISyncHubClient hub)
{
    public async Task<SyncSummary> RunAsync(string executionId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executionId);
        cancellationToken.ThrowIfCancellationRequested();
        var read = await ReadSafelyAsync(executionId, cancellationToken);
        var created = 0;
        var updated = 0;
        var unchanged = 0;
        var failed = 0;
        var complete = read.IsComplete;

        if (complete)
        {
            var decisions = await ValidateSafelyAsync(read.Deals, cancellationToken);
            // Una respuesta incompleta del validador no demuestra unicidad.
            complete = decisions is not null && decisions.Count == read.Deals.Count &&
                read.Deals.Select(deal => deal.DealId).Distinct(StringComparer.Ordinal).Count() == read.Deals.Count &&
                read.Deals.All(deal => decisions.ContainsKey(deal.DealId));
            if (complete && decisions is not null)
            {
                foreach (var deal in read.Deals)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (!decisions[deal.DealId])
                    {
                        failed++;
                        continue;
                    }

                    SyncOutcome outcome;
                    try
                    {
                        outcome = await hub.ApplyAsync(executionId, deal, cancellationToken);
                    }
                    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception)
                    {
                        // El resultado puede ser incierto; no repetir sin garantía idempotente.
                        outcome = SyncOutcome.Failed;
                    }

                    switch (outcome)
                    {
                        case SyncOutcome.Created: created++; break;
                        case SyncOutcome.ContactUpdated: updated++; break;
                        case SyncOutcome.Unchanged: unchanged++; break;
                        default: failed++; break;
                    }
                }
            }
        }

        var anySuccess = created > 0 || updated > 0 || unchanged > 0;
        var status = complete && failed == 0 ? SyncResultStatus.Completed
            : anySuccess ? SyncResultStatus.Partial : SyncResultStatus.Failed;
        var summary = new SyncSummary(status, created, updated, unchanged, failed);
        cancellationToken.ThrowIfCancellationRequested();
        await hub.ReportAsync(executionId, summary, cancellationToken);
        return summary;
    }

    private async Task<HubSpotReadResult> ReadSafelyAsync(string executionId, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.ReadAsync(executionId, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return new HubSpotReadResult([], false);
        }
    }

    private async Task<IReadOnlyDictionary<string, bool>?> ValidateSafelyAsync(
        IReadOnlyList<DealCandidate> deals, CancellationToken cancellationToken)
    {
        try
        {
            return await validator.ValidateAsync(deals, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return null;
        }
    }
}

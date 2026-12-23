using Hub.Business.Sync;

namespace Hub.Business.Sync.HubSpot;

public sealed record Page<T>(IReadOnlyList<T> Items, string? NextCursor);
public sealed record DealRecord(string? DealId, string? PipelineId, string? State);
public sealed record DealCandidate(string DealId, string? State, IReadOnlyList<string> ContactIds, bool Archived = false);
public sealed record HubSpotReadResult(IReadOnlyList<DealCandidate> Deals, bool IsComplete, HubSpotFailure? Failure = null,
    HubSpotReadStage? FailureStage = null, bool? FailureArchived = null);

public enum HubSpotFailure { Unauthorized, Forbidden, SearchLimit, InvalidResponse, Network, RateLimited, Unavailable }
public enum HubSpotReadStage { NonArchivedDeals, ArchivedDeals, Associations }

/// <summary>Clasificación sin contenido de respuesta ni credenciales.</summary>
public sealed class HubSpotSourceException(HubSpotFailure failure) : Exception("La lectura de HubSpot no está disponible.")
{
    public HubSpotFailure Failure { get; } = failure;
}

/// <summary>Indica al lector un fallo transitorio identificado por el adaptador.</summary>
public sealed class HubSpotTransientException(TimeSpan? retryAfter = null, HubSpotFailure failure = HubSpotFailure.Unavailable)
    : Exception("Fallo transitorio de HubSpot.")
{
    public TimeSpan? RetryAfter { get; } = retryAfter;
    public HubSpotFailure Failure { get; } = failure;
}

/// <summary>Puerto de solo lectura; la conexión real y sus permisos siguen pendientes.</summary>
public interface IHubSpotSource
{
    string PipelineId { get; }
    Task<Page<DealRecord>> ReadDealsAsync(bool archived, string? cursor, CancellationToken cancellationToken);
    Task<Page<string>> ReadContactIdsAsync(string dealId, string? cursor, CancellationToken cancellationToken);
}

public interface IDealReader
{
    Task<HubSpotReadResult> ReadAsync(string executionId, CancellationToken cancellationToken);
}

/// <summary>Recorre negocios no archivados y sus asociaciones sin inferir ausencia desde una lectura incompleta.</summary>
public sealed class HubSpotReader(IHubSpotSource source, Func<TimeSpan, CancellationToken, Task>? delay = null,
    SyncAttemptLogger? attemptLogger = null) : IDealReader
{
    private readonly string pipelineId = HubSpotPipelineId.Require(source.PipelineId);
    private readonly Func<TimeSpan, CancellationToken, Task> delay = delay ?? Task.Delay;

    public async Task<HubSpotReadResult> ReadAsync(string executionId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executionId);
        var candidates = new List<DealCandidate>();
        var seenDeals = new HashSet<string>(StringComparer.Ordinal);
        var complete = true;
        HubSpotFailure? failure = null;
        HubSpotReadStage? failureStage = null;
        bool? failureArchived = null;
        var stage = HubSpotReadStage.NonArchivedDeals;
        try
        {
            string? cursor = null;
            var cursors = new HashSet<string>(StringComparer.Ordinal);
            do
            {
                cancellationToken.ThrowIfCancellationRequested();
                var page = await ReadWithRetryAsync(
                    () => source.ReadDealsAsync(false, cursor, cancellationToken), executionId, cancellationToken);
                foreach (var deal in page.Items)
                {
                    if (string.IsNullOrWhiteSpace(deal.DealId) || string.IsNullOrWhiteSpace(deal.PipelineId))
                    {
                        complete = false;
                        failure = HubSpotFailure.InvalidResponse;
                        failureStage ??= stage;
                        failureArchived ??= false;
                        continue;
                    }

                    if (!string.Equals(deal.PipelineId, pipelineId, StringComparison.Ordinal)) continue;
                    if (!seenDeals.Add(deal.DealId))
                    {
                        complete = false;
                        failure = HubSpotFailure.InvalidResponse;
                        failureStage ??= stage;
                        failureArchived ??= false;
                        continue;
                    }

                    stage = HubSpotReadStage.Associations;
                    var contacts = await ReadContactsAsync(deal.DealId, executionId, cancellationToken);
                    candidates.Add(new DealCandidate(deal.DealId, deal.State, contacts));
                    stage = HubSpotReadStage.NonArchivedDeals;
                }

                cursor = NextCursor(page.NextCursor, cursors);
            } while (cursor is not null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HubSpotSourceException error)
        {
            complete = false;
            failure = error.Failure;
            failureStage = stage;
            failureArchived = false;
        }
        catch (HubSpotTransientException error)
        {
            complete = false;
            failure = error.Failure;
            failureStage = stage;
            failureArchived = false;
        }
        catch (Exception)
        {
            // No propagar respuestas externas: el resultado incompleto impide asumir ausencia o éxito.
            complete = false;
            failure = HubSpotFailure.InvalidResponse;
            failureStage = stage;
            failureArchived = false;
        }

        return new HubSpotReadResult(candidates, complete, failure, failureStage, failureArchived);
    }

    private async Task<IReadOnlyList<string>> ReadContactsAsync(string dealId, string executionId, CancellationToken cancellationToken)
    {
        var contacts = new HashSet<string>(StringComparer.Ordinal);
        string? cursor = null;
        var cursors = new HashSet<string>(StringComparer.Ordinal);
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await ReadWithRetryAsync(
                () => source.ReadContactIdsAsync(dealId, cursor, cancellationToken), executionId, cancellationToken);
            foreach (var contact in page.Items)
            {
                if (string.IsNullOrWhiteSpace(contact)) throw new InvalidOperationException("Asociación incompleta.");
                contacts.Add(contact);
            }

            cursor = NextCursor(page.NextCursor, cursors);
        } while (cursor is not null);

        return contacts.ToArray();
    }

    private async Task<T> ReadWithRetryAsync<T>(Func<Task<T>> read, string executionId, CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return await read();
            }
            catch (HubSpotTransientException error)
            {
                var retryAfter = error.RetryAfter ?? TimeSpan.FromMilliseconds(250 * attempt);
                if (attempt >= 3 || retryAfter < TimeSpan.Zero || retryAfter > TimeSpan.FromSeconds(30))
                {
                    attemptLogger?.Record(executionId, attempt, SyncAttemptResult.Failed, SyncAttemptError.TransientSource);
                    throw;
                }

                attemptLogger?.Record(executionId, attempt, SyncAttemptResult.Retrying, SyncAttemptError.TransientSource);
                await delay(retryAfter, cancellationToken);
            }
        }
    }

    private static string? NextCursor(string? next, HashSet<string> cursors)
    {
        if (next is null) return null;
        if (string.IsNullOrWhiteSpace(next) || !cursors.Add(next))
        {
            throw new InvalidOperationException("Paginación incompleta.");
        }

        return next;
    }
}

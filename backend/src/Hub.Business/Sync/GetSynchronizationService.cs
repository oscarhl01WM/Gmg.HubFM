namespace Hub.Business.Sync;

public sealed record GetSynchronizationResult(SyncExecutionStatus? Status, SyncCounts? Counts, SyncRequestError? Error);

/// <summary>Consulta el estado solo después de autorizar al actor mediante el puerto.</summary>
public sealed class GetSynchronizationService(ISyncAuthorization authorization, ISyncExecutionStore store)
{
    public async Task<GetSynchronizationResult> GetAsync(string actorId, string executionId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(executionId);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (!await authorization.CanManageAsync(actorId, cancellationToken))
            {
                return new(null, null, SyncRequestError.Forbidden);
            }

            var execution = await store.FindAsync(executionId, cancellationToken);
            return execution is null
                ? new(null, null, SyncRequestError.NotFound)
                : new(execution.Status, execution.Counts, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return new(null, null, SyncRequestError.Unavailable);
        }
    }
}

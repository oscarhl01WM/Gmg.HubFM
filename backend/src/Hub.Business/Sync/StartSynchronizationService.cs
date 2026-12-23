namespace Hub.Business.Sync;

public sealed record StartSynchronizationResult(string? ExecutionId, SyncExecutionStatus? Status, SyncRequestError? Error);

/// <summary>Solo orquesta puertos; no configura identidad, exclusión ni lanzamiento real.</summary>
public sealed class StartSynchronizationService(
    ISyncAuthorization authorization,
    ISyncExecutionCoordinator coordinator,
    ISyncExecutionLauncher launcher)
{
    public async Task<StartSynchronizationResult> StartAsync(string actorId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (!await authorization.CanManageAsync(actorId, cancellationToken))
            {
                return new(null, null, SyncRequestError.Forbidden);
            }

            var executionId = await coordinator.TryBeginAsync(cancellationToken);
            if (executionId is null)
            {
                return new(null, null, SyncRequestError.AlreadyRunning);
            }

            if (string.IsNullOrWhiteSpace(executionId))
            {
                return new(null, null, SyncRequestError.Unavailable);
            }

            await launcher.LaunchAsync(executionId, cancellationToken);
            return new(executionId, SyncExecutionStatus.Pending, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // El lanzamiento podría haber ocurrido; la recuperación y exclusión dependen de D05.
            return new(null, null, SyncRequestError.Unavailable);
        }
    }
}

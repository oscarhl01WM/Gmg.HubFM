namespace Hub.Business.Sync;

public interface ILocalStudentSyncStore
{
    Task<bool> ProcessAsync(LocalSyncItem item, CancellationToken cancellationToken);
    Task CompleteAsync(CancellationToken cancellationToken);
    Task FailAsync(CancellationToken cancellationToken);
}

/// <summary>Procesa solo una lectura completa y detiene la ejecución si se revoca el rol.</summary>
public sealed class LocalStudentSyncProcessor(ILocalSyncBatchProcess source, ILocalStudentSyncStore store, Action? onFailure = null)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            var batch = await source.ReadAsync(cancellationToken);
            if (!batch.IsComplete)
            {
                onFailure?.Invoke();
                await store.FailAsync(CancellationToken.None);
                return;
            }
            foreach (var item in batch.Items)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!await store.ProcessAsync(item, cancellationToken))
                {
                    onFailure?.Invoke();
                    await store.FailAsync(CancellationToken.None);
                    return;
                }
            }
            await store.CompleteAsync(cancellationToken);
        }
        catch (Exception)
        {
            // El estado persistido conserva solo los resultados cuya transacción terminó.
            onFailure?.Invoke();
            try { await store.FailAsync(CancellationToken.None); }
            catch (Exception) { /* La siguiente ejecución recupera un estado abandonado. */ }
        }
    }
}

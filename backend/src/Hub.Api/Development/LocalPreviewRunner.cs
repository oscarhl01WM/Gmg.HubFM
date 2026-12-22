namespace Hub.Api.Development;

public interface ILocalPreviewProcess
{
    Task<LocalPreviewReport> RunAsync(CancellationToken cancellationToken);
}

/// <summary>Evita ejecuciones simultáneas en el proceso local de desarrollo.</summary>
public sealed class LocalPreviewRunner(ILocalPreviewProcess process)
{
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task<LocalPreviewReport?> TryRunAsync(CancellationToken cancellationToken)
    {
        if (!await gate.WaitAsync(0, cancellationToken)) return null;
        try { return await process.RunAsync(cancellationToken); }
        finally { gate.Release(); }
    }
}

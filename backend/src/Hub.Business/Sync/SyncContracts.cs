namespace Hub.Business.Sync;

/// <summary>La implementación debe garantizar exclusión durable según D04/D05.</summary>
public interface ISyncExecutionStore
{
    Task<SyncExecution?> FindAsync(string executionId, CancellationToken cancellationToken);
}

/// <summary>La adquisición debe ser atómica y compartida entre instancias.</summary>
public interface ISyncExecutionCoordinator
{
    Task<string?> TryBeginAsync(CancellationToken cancellationToken);
}

/// <summary>Solicita la ejecución del caso de uso de sincronización.</summary>
public interface ISyncExecutionLauncher
{
    Task LaunchAsync(string executionId, CancellationToken cancellationToken);
}

public interface ISyncAuthorization
{
    Task<bool> CanManageAsync(string actorId, CancellationToken cancellationToken);
}

public enum SyncRequestError
{
    Forbidden,
    AlreadyRunning,
    Unavailable,
    NotFound
}

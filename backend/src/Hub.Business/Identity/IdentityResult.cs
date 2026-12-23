namespace Hub.Business.Identity;

public enum IdentityResult
{
    Unspecified,
    Success,
    InvalidInput,
    NotFound,
    NotAuthorized,
    DuplicateEmail,
    LastActiveSuperAdmin,
    ConcurrentChange,
    DeliveryFailed,
    IneligibleTarget,
}

public interface IIdentityUnitOfWork
{
    // Confirma solo Success y aísla de forma atómica las operaciones participantes ante concurrencia.
    // Las implementaciones de cuentas, sesiones y enlaces deben participar en la misma transacción.
    Task<IdentityResult> ExecuteAtomicallyAsync(
        Func<CancellationToken, Task<IdentityResult>> operation,
        CancellationToken cancellationToken);
}

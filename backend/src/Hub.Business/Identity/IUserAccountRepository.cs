using Hub.Models.Identity;

namespace Hub.Business.Identity;

public interface IUserAccountRepository
{
    Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    // Busca cuentas activas o pendientes, sin distinguir mayúsculas ni aplicar equivalencias de dominio.
    Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken);

    Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken);

    Task AddAsync(UserAccount account, CancellationToken cancellationToken);

    Task UpdateAsync(UserAccount account, CancellationToken cancellationToken);
}

using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hub.Repositories.Identity;

public sealed class UserAccountRepository(HubDbContext db) : IUserAccountRepository
{
    // Evita reutilizar el estado leído al validar la sesión antes de iniciar la transacción.
    public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        db.Accounts.SingleOrDefaultAsync(x => x.Status != UserAccountStatus.Deactivated && x.Email == email, cancellationToken);

    public async Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) =>
        await db.Accounts.OrderBy(x => x.Email).ThenBy(x => x.Id).ToListAsync(cancellationToken);

    public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) =>
        db.Accounts.CountAsync(x => x.Role == UserRole.SuperAdmin && x.Status == UserAccountStatus.Active, cancellationToken);

    public async Task AddAsync(UserAccount account, CancellationToken cancellationToken) =>
        await db.Accounts.AddAsync(account, cancellationToken);

    public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        db.Accounts.Update(account);
        return Task.CompletedTask;
    }
}

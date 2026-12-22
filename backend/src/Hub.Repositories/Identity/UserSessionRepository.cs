using Hub.Business.Identity;
using Hub.Models.Identity;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hub.Repositories.Identity;

public sealed class UserSessionRepository(HubDbContext db, IClock clock) : IUserSessionRepository, ISessionRevoker
{
    public async Task AddAsync(UserSession session, CancellationToken cancellationToken) => await db.Sessions.AddAsync(session, cancellationToken);

    public Task<UserSession?> FindByIdAsync(Guid sessionId, CancellationToken cancellationToken) =>
        db.Sessions.SingleOrDefaultAsync(x => x.Id == sessionId, cancellationToken);

    public async Task RevokeAllAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var sessions = await db.Sessions.Where(x => x.UserId == accountId && x.RevokedAtUtc == null).ToListAsync(cancellationToken);
        foreach (var session in sessions)
        {
            session.RevokedAtUtc = clock.UtcNow;
        }
    }
}

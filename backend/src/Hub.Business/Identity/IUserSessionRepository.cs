using Hub.Models.Identity;

namespace Hub.Business.Identity;

public interface IUserSessionRepository
{
    Task AddAsync(UserSession session, CancellationToken cancellationToken);
    Task<UserSession?> FindByIdAsync(Guid sessionId, CancellationToken cancellationToken);
}

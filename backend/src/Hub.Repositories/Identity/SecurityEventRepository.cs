using Hub.Business.Identity;
using Hub.Models.Identity;
using Hub.Repositories.Persistence;

namespace Hub.Repositories.Identity;

public sealed class SecurityEventRepository(HubDbContext db) : ISecurityEventRepository
{
    public async Task AppendAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(securityEvent);
        securityEvent.ValidateForWrite();
        await db.SecurityEvents.AddAsync(securityEvent, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}

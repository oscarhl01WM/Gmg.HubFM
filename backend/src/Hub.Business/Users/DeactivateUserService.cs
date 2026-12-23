using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Business.Users;

public sealed class DeactivateUserService(
    IUserAccountRepository accounts,
    IIdentityUnitOfWork unitOfWork,
    ISessionRevoker sessions,
    IPasswordLinkService links,
    IClock clock,
    ISecurityEventSink securityEvents)
{
    public async Task<IdentityResult> DeactivateAsync(
        Guid actorId,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            var actor = await accounts.FindByIdAsync(actorId, token);
            if (actor is null || actor.Role != UserRole.SuperAdmin || !actor.CanSignIn() || actor.MustChangePassword)
            {
                return IdentityResult.NotAuthorized;
            }

            var target = await accounts.FindByIdAsync(targetId, token);
            if (target is null)
            {
                return IdentityResult.NotFound;
            }

            if (target.Status == UserAccountStatus.Deactivated)
            {
                return IdentityResult.Success;
            }

            if (target.Role == UserRole.SuperAdmin && target.Status == UserAccountStatus.Active)
            {
                var activeSuperAdmins = await accounts.CountActiveSuperAdminsAsync(token);
                if (activeSuperAdmins <= 1)
                {
                    return IdentityResult.LastActiveSuperAdmin;
                }
            }

            target.Status = UserAccountStatus.Deactivated;
            await accounts.UpdateAsync(target, token);
            await sessions.RevokeAllAsync(target.Id, token);
            await links.InvalidateAsync(target.Id, token);
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountDeactivated,
                SecurityEventOutcome.Succeeded, clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = target.Id.ToString("D"),
            }, token);
            return IdentityResult.Success;
        }, cancellationToken);

        var outcome = result switch
        {
            IdentityResult.Success => SecurityEventOutcome.Succeeded,
            IdentityResult.NotAuthorized => SecurityEventOutcome.Denied,
            _ => SecurityEventOutcome.Failed,
        };

        if (result != IdentityResult.Success)
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountDeactivated,
                outcome, clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = targetId.ToString("D"),
            }, cancellationToken);

        return result;
    }
}

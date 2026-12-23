using Hub.Business.Identity;
using Hub.Models.Enums;
using Hub.Models.Identity;

namespace Hub.Business.Users;

public sealed class SetCrossPortfolioEditService(
    IUserAccountRepository accounts,
    IIdentityUnitOfWork unitOfWork,
    ISecurityEventSink securityEvents,
    IClock clock)
{
    public async Task<IdentityResult> SetAsync(
        Guid actorId,
        Guid targetId,
        bool enabled,
        CancellationToken cancellationToken)
    {
        var changed = false;
        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            var actor = await accounts.FindByIdAsync(actorId, token);
            if (actor is null || !actor.CanSignIn() || actor.MustChangePassword || actor.Role != UserRole.SuperAdmin)
                return IdentityResult.NotAuthorized;

            var target = await accounts.FindByIdAsync(targetId, token);
            if (target is null) return IdentityResult.NotFound;
            if (target.Status != UserAccountStatus.Active || target.Role != UserRole.Coordination)
                return IdentityResult.IneligibleTarget;
            if (target.CanEditAcrossPortfolios == enabled) return IdentityResult.Success;

            target.CanEditAcrossPortfolios = enabled;
            await accounts.UpdateAsync(target, token);
            await securityEvents.WriteAsync(new SecurityEvent(actor.Id,
                SecurityEventAction.CrossPortfolioPermissionChanged,
                SecurityEventOutcome.Succeeded, clock.UtcNow.ToUniversalTime())
            {
                TargetType = "Account",
                TargetId = target.Id.ToString("D"),
                AuthorizationBasis = AuthorizationBasis.SuperAdmin,
                Reason = enabled ? "Granted" : "Revoked",
            }, token);
            changed = true;
            return IdentityResult.Success;
        }, cancellationToken);

        if (result != IdentityResult.Success)
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.CrossPortfolioPermissionChanged,
                result == IdentityResult.NotAuthorized ? SecurityEventOutcome.Denied : SecurityEventOutcome.Failed,
                clock.UtcNow.ToUniversalTime())
            {
                TargetType = "Account",
                TargetId = targetId.ToString("D"),
                AuthorizationBasis = result == IdentityResult.NotAuthorized ? AuthorizationBasis.Denied : AuthorizationBasis.SuperAdmin,
                Reason = result.ToString(),
            }, cancellationToken);
        else if (!changed)
            return IdentityResult.Success;

        return result;
    }
}

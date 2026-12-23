using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Business.Users;

public sealed class EditUserRoleService(IUserAccountRepository accounts, IIdentityUnitOfWork unitOfWork, IClock clock, ISecurityEventSink events)
{
    public async Task<IdentityResult> ChangeRoleAsync(Guid actorId, Guid targetId, UserRole role, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            var actor = await accounts.FindByIdAsync(actorId, token);
            if (actor is null || !actor.CanSignIn() || actor.MustChangePassword || actor.Role != UserRole.SuperAdmin) return IdentityResult.NotAuthorized;
            if (!Enum.IsDefined(role)) return IdentityResult.InvalidInput;
            var target = await accounts.FindByIdAsync(targetId, token);
            if (target is null) return IdentityResult.NotFound;
            if (target.Role == UserRole.SuperAdmin && target.Status == UserAccountStatus.Active && role != UserRole.SuperAdmin
                && await accounts.CountActiveSuperAdminsAsync(token) <= 1) return IdentityResult.LastActiveSuperAdmin;
            var roleChanged = target.Role != role;
            target.Role = role;
            if (role != UserRole.Coordination || target.Status != UserAccountStatus.Active)
                target.CanEditAcrossPortfolios = false;
            await accounts.UpdateAsync(target, token);
            if (roleChanged)
                await events.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountUpdated,
                    SecurityEventOutcome.Succeeded, clock.UtcNow)
                {
                    TargetType = "Account",
                    TargetId = target.Id.ToString("D"),
                    Reason = "RoleChanged",
                }, token);
            return IdentityResult.Success;
        }, cancellationToken);
        if (result != IdentityResult.Success)
            await events.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountUpdated,
                result == IdentityResult.NotAuthorized ? SecurityEventOutcome.Denied : SecurityEventOutcome.Failed,
                clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = targetId.ToString("D"),
            }, cancellationToken);
        return result;
    }
}

using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Business.Users;

public sealed class ReactivateTemporaryUserService(
    IUserAccountRepository accounts, IIdentityUnitOfWork unitOfWork, IPasswordCredentialService credentials,
    ISessionRevoker sessions, ISecurityEventSink events, IClock clock)
{
    public async Task<IdentityResult> ReactivateAsync(Guid actorId, Guid targetId, string temporaryPassword, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            var actor = await accounts.FindByIdAsync(actorId, token);
            if (actor is null || !actor.CanSignIn() || actor.MustChangePassword || actor.Role != UserRole.SuperAdmin) return IdentityResult.NotAuthorized;
            var target = await accounts.FindByIdAsync(targetId, token);
            if (target is null) return IdentityResult.NotFound;
            if (target.Status != UserAccountStatus.Deactivated || PasswordPolicy.Validate(temporaryPassword).Count != 0) return IdentityResult.InvalidInput;
            if (await accounts.FindByEmailAsync(target.Email, token) is not null) return IdentityResult.DuplicateEmail;
            if (!string.IsNullOrEmpty(target.PasswordHash)
                && credentials.Verify(target, target.PasswordHash, temporaryPassword) is PasswordVerificationOutcome.Success or PasswordVerificationOutcome.SuccessRehashNeeded)
                return IdentityResult.InvalidInput;
            target.PasswordHash = credentials.Hash(target, temporaryPassword);
            target.MustChangePassword = true;
            target.CanEditAcrossPortfolios = false;
            target.Status = UserAccountStatus.Active;
            await accounts.UpdateAsync(target, token);
            await sessions.RevokeAllAsync(target.Id, token);
            await events.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountReactivationRequested,
                SecurityEventOutcome.Succeeded, clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = target.Id.ToString("D"),
            }, token);
            return IdentityResult.Success;
        }, cancellationToken);
        if (result != IdentityResult.Success)
            await events.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountReactivationRequested,
                result == IdentityResult.NotAuthorized ? SecurityEventOutcome.Denied : SecurityEventOutcome.Failed,
                clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = targetId.ToString("D"),
            }, cancellationToken);
        return result;
    }
}

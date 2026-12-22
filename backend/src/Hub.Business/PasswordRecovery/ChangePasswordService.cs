using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Business.PasswordRecovery;

public sealed class ChangePasswordService(
    IUserAccountRepository accounts,
    IIdentityUnitOfWork unitOfWork,
    IPasswordCredentialService credentials,
    ISessionRevoker sessions,
    ISecurityEventSink securityEvents,
    IClock clock)
{
    // El identificador debe provenir exclusivamente de una sesión autenticada por el servidor.
    public async Task<IdentityResult> ChangeAsync(
        Guid sessionAccountId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            var account = await accounts.FindByIdAsync(sessionAccountId, token);
            if (account is null || !account.CanSignIn())
            {
                return IdentityResult.NotAuthorized;
            }

            if (string.IsNullOrEmpty(currentPassword) || PasswordPolicy.Validate(newPassword).Count != 0
                || string.Equals(currentPassword, newPassword, StringComparison.Ordinal))
            {
                return IdentityResult.InvalidInput;
            }

            var verification = credentials.Verify(account, account.PasswordHash!, currentPassword);
            if (verification is not (PasswordVerificationOutcome.Success or PasswordVerificationOutcome.SuccessRehashNeeded))
            {
                return IdentityResult.InvalidInput;
            }

            account.PasswordHash = credentials.Hash(account, newPassword);
            account.MustChangePassword = false;
            await accounts.UpdateAsync(account, token);
            await sessions.RevokeAllAsync(account.Id, token);
            return IdentityResult.Success;
        }, cancellationToken);

        var outcome = result switch
        {
            IdentityResult.Success => SecurityEventOutcome.Succeeded,
            IdentityResult.NotAuthorized => SecurityEventOutcome.Denied,
            _ => SecurityEventOutcome.Failed,
        };
        securityEvents.Write(new SecurityEvent(sessionAccountId, SecurityEventAction.PasswordChanged, outcome, clock.UtcNow));
        return result;
    }
}

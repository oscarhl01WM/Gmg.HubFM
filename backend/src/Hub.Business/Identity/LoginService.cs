using Hub.Models.Enums;
using Hub.Models.Identity;

namespace Hub.Business.Identity;

public sealed record LoginResult(IdentityResult Result, UserAccount? Account, UserSession? Session);

public sealed class LoginService(
    IUserAccountRepository accounts,
    IUserSessionRepository sessions,
    IIdentityUnitOfWork unitOfWork,
    IPasswordCredentialService credentials,
    IClock clock,
    ISecurityEventSink securityEvents)
{
    public async Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken)
    {
        UserAccount? authenticatedAccount = null;
        UserSession? createdSession = null;
        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return IdentityResult.NotAuthorized;
            var account = await accounts.FindByEmailAsync(email, token);
            if (account is null || !account.CanSignIn()) return IdentityResult.NotAuthorized;
            var verified = credentials.Verify(account, account.PasswordHash!, password);
            if (verified is not (PasswordVerificationOutcome.Success or PasswordVerificationOutcome.SuccessRehashNeeded)) return IdentityResult.NotAuthorized;
            if (verified == PasswordVerificationOutcome.SuccessRehashNeeded)
            {
                account.PasswordHash = credentials.Hash(account, password);
                await accounts.UpdateAsync(account, token);
            }
            authenticatedAccount = account;
            createdSession = new UserSession { Id = Guid.NewGuid(), UserId = account.Id, CreatedAtUtc = clock.UtcNow, ExpiresAtUtc = clock.UtcNow.AddHours(12) };
            await sessions.AddAsync(createdSession, token);
            await securityEvents.WriteAsync(new SecurityEvent(account.Id, SecurityEventAction.SignIn,
                SecurityEventOutcome.Succeeded, clock.UtcNow), token);
            return IdentityResult.Success;
        }, cancellationToken);
        if (result != IdentityResult.Success)
            await securityEvents.WriteAsync(new SecurityEvent(null, SecurityEventAction.SignIn,
                SecurityEventOutcome.Denied, clock.UtcNow), cancellationToken);
        return result == IdentityResult.Success ? new(result, authenticatedAccount, createdSession) : new(result, null, null);
    }
}

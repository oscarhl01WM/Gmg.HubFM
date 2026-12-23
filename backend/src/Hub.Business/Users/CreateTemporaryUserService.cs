using Hub.Models.Enums;
using System.Net.Mail;
using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Business.Users;

public sealed class CreateTemporaryUserService(
    IUserAccountRepository accounts,
    IIdentityUnitOfWork unitOfWork,
    IPasswordCredentialService credentials,
    IClock clock,
    ISecurityEventSink securityEvents)
{
    public async Task<IdentityResult> CreateAsync(Guid actorId, string email, UserRole role, string temporaryPassword, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            var actor = await accounts.FindByIdAsync(actorId, token);
            if (actor is null || actor.Role != UserRole.SuperAdmin || !actor.CanSignIn() || actor.MustChangePassword)
            {
                return IdentityResult.NotAuthorized;
            }

            if (!MailAddress.TryCreate(email, out var address)
                || !string.Equals(email, address.Address, StringComparison.Ordinal)
                || !Enum.IsDefined(role)
                || PasswordPolicy.Validate(temporaryPassword).Count != 0)
            {
                return IdentityResult.InvalidInput;
            }

            if (await accounts.FindByEmailAsync(email, token) is not null)
            {
                return IdentityResult.DuplicateEmail;
            }

            var account = new UserAccount
            {
                Id = Guid.NewGuid(), Email = email, Role = role, Status = UserAccountStatus.Active,
                MustChangePassword = true, CreatedAtUtc = clock.UtcNow.ToUniversalTime(), CreatedByUserId = actor.Id,
            };
            account.PasswordHash = credentials.Hash(account, temporaryPassword);
            await accounts.AddAsync(account, token);
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountCreated,
                SecurityEventOutcome.Succeeded, clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = account.Id.ToString("D"),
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
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountCreated, outcome, clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = null,
            }, cancellationToken);
        return result;
    }
}

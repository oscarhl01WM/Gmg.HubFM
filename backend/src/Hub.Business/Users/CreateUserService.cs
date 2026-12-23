using Hub.Models.Enums;
using System.Net.Mail;
using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Business.Users;

public sealed class CreateUserService(
    IUserAccountRepository accounts,
    IIdentityUnitOfWork unitOfWork,
    IPasswordLinkService links,
    IPasswordLinkSettings settings,
    IPasswordLinkUrlFactory linkUrls,
    IEmailSender emailSender,
    IClock clock,
    ISecurityEventSink securityEvents)
{
    public async Task<IdentityResult> CreateAsync(
        Guid actorId,
        string email,
        UserRole role,
        CancellationToken cancellationToken)
    {
        UserAccount? createdAccount = null;
        IssuedPasswordLink? issuedLink = null;

        var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
        {
            var actor = await accounts.FindByIdAsync(actorId, token);
            if (actor is null || actor.Role != UserRole.SuperAdmin || !actor.CanSignIn() || actor.MustChangePassword)
            {
                return IdentityResult.NotAuthorized;
            }

            if (!MailAddress.TryCreate(email, out var address)
                || !string.Equals(email, address.Address, StringComparison.Ordinal)
                || !Enum.IsDefined(role))
            {
                return IdentityResult.InvalidInput;
            }

            if (await accounts.FindByEmailAsync(email, token) is not null)
            {
                return IdentityResult.DuplicateEmail;
            }

            var lifetime = await settings.GetLifetimeAsync(token);
            if (lifetime <= TimeSpan.Zero)
            {
                return IdentityResult.InvalidInput;
            }

            createdAccount = new UserAccount
            {
                Id = Guid.NewGuid(),
                Email = email,
                Role = role,
                Status = UserAccountStatus.PendingInitialPassword,
                CreatedAtUtc = clock.UtcNow.ToUniversalTime(),
                CreatedByUserId = actor.Id,
            };

            await accounts.AddAsync(createdAccount, token);
            issuedLink = await links.IssueAsync(createdAccount.Id, PasswordLinkPurpose.InitialPassword, lifetime, token);
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountCreated,
                SecurityEventOutcome.Succeeded, clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = createdAccount.Id.ToString("D"),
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
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountCreated, outcome, clock.UtcNow), cancellationToken);

        if (result == IdentityResult.Success)
        {
            if (createdAccount is null || issuedLink is null)
            {
                throw new InvalidOperationException("El alta no produjo un enlace válido.");
            }

            try
            {
                var url = linkUrls.Create(createdAccount.Id, issuedLink.Token);
                if (!url.IsAbsoluteUri || url.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("El enlace debe utilizar HTTPS.");
                }
                var delivery = await emailSender.SendPasswordLinkAsync(createdAccount.Email, url, cancellationToken);
                if (delivery != EmailDeliveryOutcome.AcceptedByService)
                {
                    result = IdentityResult.DeliveryFailed;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // La cuenta queda pendiente sin exponer información del proveedor o destinatario.
                result = IdentityResult.DeliveryFailed;
            }

            await securityEvents.WriteAsync(new SecurityEvent(
                actorId,
                SecurityEventAction.PasswordLinkDelivery,
                result == IdentityResult.Success ? SecurityEventOutcome.Succeeded : SecurityEventOutcome.Failed,
                clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = createdAccount.Id.ToString("D"),
            }, cancellationToken);
        }

        return result;
    }
}

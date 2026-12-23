using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Business.Users;

public sealed class ReactivateUserService(
    IUserAccountRepository accounts,
    IIdentityUnitOfWork unitOfWork,
    IPasswordLinkService links,
    IPasswordLinkSettings settings,
    IPasswordLinkUrlFactory linkUrls,
    IEmailSender emailSender,
    IClock clock,
    ISecurityEventSink securityEvents)
{
    public async Task<IdentityResult> ReactivateAsync(
        Guid actorId,
        Guid targetId,
        CancellationToken cancellationToken)
    {
        string? recipient = null;
        IssuedPasswordLink? issuedLink = null;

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

            if (target.Status != UserAccountStatus.Deactivated)
            {
                return IdentityResult.InvalidInput;
            }

            if (await accounts.FindByEmailAsync(target.Email, token) is not null)
            {
                return IdentityResult.DuplicateEmail;
            }

            var lifetime = await settings.GetLifetimeAsync(token);
            if (lifetime <= TimeSpan.Zero)
            {
                return IdentityResult.InvalidInput;
            }

            issuedLink = await links.IssueAsync(target.Id, PasswordLinkPurpose.Reactivation, lifetime, token);
            recipient = target.Email;
            target.CanEditAcrossPortfolios = false;
            target.Status = UserAccountStatus.PendingReactivation;
            await accounts.UpdateAsync(target, token);
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountReactivationRequested,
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
            await securityEvents.WriteAsync(new SecurityEvent(actorId, SecurityEventAction.AccountReactivationRequested,
                outcome, clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = targetId.ToString("D"),
            }, cancellationToken);

        if (result == IdentityResult.Success)
        {
            if (recipient is null || issuedLink is null)
            {
                throw new InvalidOperationException("La reactivación no produjo un enlace válido.");
            }

            try
            {
                var url = linkUrls.Create(targetId, issuedLink.Token);
                if (!url.IsAbsoluteUri || url.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("El enlace debe utilizar HTTPS.");
                }
                var delivery = await emailSender.SendPasswordLinkAsync(recipient, url, cancellationToken);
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
                // El enlace anterior ya se invalidó; no se exponen datos del proveedor o destinatario.
                result = IdentityResult.DeliveryFailed;
            }

            await securityEvents.WriteAsync(new SecurityEvent(
                actorId,
                SecurityEventAction.PasswordLinkDelivery,
                result == IdentityResult.Success ? SecurityEventOutcome.Succeeded : SecurityEventOutcome.Failed,
                clock.UtcNow)
            {
                TargetType = "Account",
                TargetId = targetId.ToString("D"),
            }, cancellationToken);
        }

        return result;
    }
}

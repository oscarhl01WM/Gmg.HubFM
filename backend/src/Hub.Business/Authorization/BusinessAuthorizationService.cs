using Hub.Business.Identity;
using Hub.Business.Coverages;
using Hub.Models.Enums;
using Hub.Models.Identity;

namespace Hub.Business.Authorization;

public sealed class BusinessAuthorizationService(
    IUserAccountRepository accounts,
    ICoverageAuthorizationReader coverageReader,
    ISecurityEventSink securityEvents,
    IClock clock,
    LocalDateProvider? coverageDate = null)
{
    public async Task<AuthorizationDecision> AuthorizeAsync(
        BusinessAuthorizationContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(context.TargetType);
        if (context.TargetType.Length > 80) throw new ArgumentOutOfRangeException(nameof(context));
        if (context.Action == ProtectedBusinessAction.Mutate && context.BusinessId is null)
            throw new ArgumentException("Una mutación debe identificar el negocio.", nameof(context));

        var actor = context.ActorAccountId == Guid.Empty
            ? null
            : await accounts.FindByIdAsync(context.ActorAccountId, cancellationToken);
        UserAccount? owner = null;
        if (context.OwnerAccountId is Guid ownerId)
        {
            owner = ownerId == actor?.Id
                ? actor
                : await accounts.FindByIdAsync(ownerId, cancellationToken);
        }

        var decision = await EvaluateAsync(context, actor, owner, cancellationToken);
        if (context.Action == ProtectedBusinessAction.Mutate || !decision.Allowed)
        {
            var action = context.Action == ProtectedBusinessAction.Read
                ? SecurityEventAction.BusinessReadDenied
                : SecurityEventAction.BusinessMutationDecision;
            var outcome = decision.Allowed ? SecurityEventOutcome.Succeeded : SecurityEventOutcome.Denied;
            await securityEvents.WriteAsync(new SecurityEvent(actor?.Id, action, outcome, clock.UtcNow.ToUniversalTime())
            {
                TargetType = context.TargetType,
                TargetId = context.BusinessId?.ToString("D"),
                AuthorizationBasis = decision.AuthorizationBasis,
                Reason = decision.ReasonCode.ToString(),
                CoverageId = decision.CoverageId,
            }, cancellationToken);
        }

        return decision;
    }

    private async Task<AuthorizationDecision> EvaluateAsync(
        BusinessAuthorizationContext context,
        UserAccount? actor,
        UserAccount? owner,
        CancellationToken cancellationToken)
    {
        if (actor is null)
            return Deny(AuthorizationReasonCode.AccountNotFound);
        if (!actor.CanSignIn() || actor.MustChangePassword)
            return Deny(AuthorizationReasonCode.AccountInactive);
        if (actor.Role is not (UserRole.SuperAdmin or UserRole.Coordination))
            return Deny(AuthorizationReasonCode.UnsupportedRole);

        if (context.Action == ProtectedBusinessAction.Read)
        {
            return Allow(actor.Role == UserRole.SuperAdmin
                ? AuthorizationBasis.SuperAdmin
                : AuthorizationBasis.CoordinationRead);
        }

        if (context.Action != ProtectedBusinessAction.Mutate)
            return Deny(AuthorizationReasonCode.NoApplicablePermission);
        if (context.BusinessId is null)
            return Deny(AuthorizationReasonCode.MissingBusinessId);
        if (context.BusinessState is not BusinessLifecycleState.Active)
        {
            var reason = context.BusinessState is BusinessLifecycleState.Unknown
                ? AuthorizationReasonCode.BusinessStateUnavailable
                : AuthorizationReasonCode.HistoricalBusiness;
            return Deny(reason);
        }
        if (actor.Role == UserRole.SuperAdmin)
            return Allow(AuthorizationBasis.SuperAdmin);

        if (owner is not null
            && owner.Id == actor.Id
            && owner.Role == UserRole.Coordination
            && owner.Status == UserAccountStatus.Active)
            return Allow(AuthorizationBasis.OwnPortfolio);

        if (actor.Role == UserRole.Coordination && actor.CanEditAcrossPortfolios)
            return Allow(AuthorizationBasis.CrossPortfolioPermission);

        if (owner is not null && owner.Role == UserRole.Coordination
            && context.OwnerAccountId is Guid portfolioOwnerId && owner.Id != actor.Id)
        {
            DateOnly today;
            try { today = (coverageDate ?? new LocalDateProvider(clock)).Today(); }
            catch (TimeZoneNotFoundException) { return Deny(AuthorizationReasonCode.MissingLocalDate); }
            catch (InvalidTimeZoneException) { return Deny(AuthorizationReasonCode.MissingLocalDate); }
            var match = await coverageReader.FindActiveCoverageAsync(actor.Id, portfolioOwnerId, today, cancellationToken);
            if (match is not null)
                return new AuthorizationDecision(true, AuthorizationBasis.ActiveCoverage, AuthorizationReasonCode.Allowed, match.CoverageId);
        }

        return Deny(owner is null ? AuthorizationReasonCode.OwnerNotResolved : AuthorizationReasonCode.NoApplicablePermission);
    }

    private static AuthorizationDecision Allow(AuthorizationBasis basis) =>
        new(true, basis, AuthorizationReasonCode.Allowed);

    private static AuthorizationDecision Deny(AuthorizationReasonCode reason) =>
        new(false, AuthorizationBasis.Denied, reason);
}

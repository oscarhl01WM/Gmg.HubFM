using Hub.Models.Enums;

namespace Hub.Business.Authorization;

public enum AuthorizationReasonCode
{
    Allowed,
    AccountNotFound,
    AccountInactive,
    UnsupportedRole,
    MissingBusinessId,
    MissingLocalDate,
    HistoricalBusiness,
    BusinessStateUnavailable,
    OwnerNotResolved,
    NoApplicablePermission,
}

public sealed record AuthorizationDecision(
    bool Allowed,
    AuthorizationBasis AuthorizationBasis,
    AuthorizationReasonCode ReasonCode,
    Guid? CoverageId = null);

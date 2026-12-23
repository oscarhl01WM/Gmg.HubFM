namespace Hub.Models.Enums;

public enum SecurityEventAction
{
    AccountCreated,
    AccountUpdated,
    AccountDeactivated,
    AccountReactivationRequested,
    SignIn,
    PasswordRecoveryRequested,
    PasswordReset,
    PasswordChanged,
    GeneralSettingsUpdated,
    PasswordLinkDelivery,
    CrossPortfolioPermissionChanged,
    BusinessMutationDecision,
    BusinessReadDenied,
    CoverageCreated,
    CoverageDatesChanged,
    CoverageRevoked,
}

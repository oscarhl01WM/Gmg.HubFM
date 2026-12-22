namespace Hub.Models.Identity;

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
}

public enum SecurityEventOutcome
{
    Succeeded,
    Failed,
    Denied,
}

public sealed record SecurityEvent(
    Guid? ActorId,
    SecurityEventAction Action,
    SecurityEventOutcome Outcome,
    DateTimeOffset OccurredAt);

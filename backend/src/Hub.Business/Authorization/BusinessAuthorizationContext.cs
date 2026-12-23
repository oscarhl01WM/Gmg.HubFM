namespace Hub.Business.Authorization;

public enum ProtectedBusinessAction
{
    Read,
    Mutate,
}

public enum BusinessLifecycleState
{
    Unknown,
    Active,
    Graduated,
    Excluded,
    VoluntaryWithdrawal,
}

public sealed record BusinessAuthorizationContext(
    Guid ActorAccountId,
    ProtectedBusinessAction Action,
    Guid? BusinessId,
    BusinessLifecycleState BusinessState,
    Guid? OwnerAccountId,
    DateOnly? LocalDate,
    string TargetType = "Business");

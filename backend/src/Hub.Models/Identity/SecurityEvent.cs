using Hub.Models.Enums;

namespace Hub.Models.Identity;

public sealed record SecurityEvent(
    Guid? ActorAccountId,
    SecurityEventAction Action,
    SecurityEventOutcome Outcome,
    DateTimeOffset OccurredAtUtc)
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public string? TargetType { get; init; }

    public string? TargetId { get; init; }

    public AuthorizationBasis? AuthorizationBasis { get; init; }

    public string? Reason { get; init; }

    public Guid? CoverageId { get; init; }

    // Compatibility aliases for existing operational log assertions.
    public Guid? ActorId => ActorAccountId;

    public DateTimeOffset OccurredAt => OccurredAtUtc;

    public void Validate()
    {
        if (Id == Guid.Empty) throw new ArgumentException("El ID del evento es obligatorio.", nameof(Id));
        if (!Enum.IsDefined(Action)) throw new ArgumentOutOfRangeException(nameof(Action));
        if (!Enum.IsDefined(Outcome)) throw new ArgumentOutOfRangeException(nameof(Outcome));
        if (TargetType is { Length: > 80 } || TargetId is { Length: > 450 } || Reason is { Length: > 512 })
            throw new ArgumentException("El contexto del evento excede el tamaño permitido.");

        var requiresTargetType = Action is SecurityEventAction.CrossPortfolioPermissionChanged
            or SecurityEventAction.BusinessMutationDecision
            or SecurityEventAction.BusinessReadDenied;
        var requiresTargetId = Action is SecurityEventAction.CrossPortfolioPermissionChanged
            or SecurityEventAction.BusinessMutationDecision;
        var requiresAuthorizationBasis = Action is SecurityEventAction.CrossPortfolioPermissionChanged
            or SecurityEventAction.BusinessMutationDecision
            or SecurityEventAction.BusinessReadDenied;

        if (requiresTargetType && string.IsNullOrWhiteSpace(TargetType))
            throw new ArgumentException("El tipo de objetivo es obligatorio para este evento.", nameof(TargetType));
        if (requiresTargetId && string.IsNullOrWhiteSpace(TargetId))
            throw new ArgumentException("El ID de objetivo es obligatorio para este evento.", nameof(TargetId));
        if (requiresAuthorizationBasis && AuthorizationBasis is null)
            throw new ArgumentException("La base de autorización es obligatoria para este evento.", nameof(AuthorizationBasis));
    }
    /// <summary>Aplica restricciones nuevas al insertar sin invalidar eventos históricos.</summary>
    public void ValidateForWrite()
    {
        Validate();
        var requiresCoverage = Action == SecurityEventAction.BusinessMutationDecision
            && Outcome == SecurityEventOutcome.Succeeded
            && AuthorizationBasis == Hub.Models.Enums.AuthorizationBasis.ActiveCoverage;
        if (requiresCoverage && (!CoverageId.HasValue || CoverageId.Value == Guid.Empty))
            throw new ArgumentException("La decisión por cobertura requiere identificarla.", nameof(CoverageId));
        if (!requiresCoverage && CoverageId.HasValue)
            throw new ArgumentException("La cobertura solo corresponde a una decisión permitida por cobertura.", nameof(CoverageId));
    }
}

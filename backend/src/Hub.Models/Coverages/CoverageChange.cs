namespace Hub.Models.Coverages;

public enum CoverageChangeAction
{
    Created,
    DatesChanged,
    Revoked,
}

/// <summary>Instantánea inmutable de un cambio administrativo de cobertura.</summary>
public sealed class CoverageChange
{
    private CoverageChange() { }

    public Guid Id { get; private set; }
    public Guid CoverageId { get; private set; }
    public Guid ActorAccountId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public CoverageChangeAction Action { get; private set; }
    public DateOnly? PreviousStartDate { get; private set; }
    public DateOnly? PreviousEndDate { get; private set; }
    public DateOnly NewStartDate { get; private set; }
    public DateOnly NewEndDate { get; private set; }
    public Guid SecurityEventId { get; private set; }

    public static CoverageChange Create(Coverage coverage, Guid actorAccountId, Guid securityEventId,
        DateTimeOffset occurredAtUtc, CoverageChangeAction action,
        DateOnly? previousStartDate = null, DateOnly? previousEndDate = null)
    {
        ArgumentNullException.ThrowIfNull(coverage);
        if (actorAccountId == Guid.Empty || securityEventId == Guid.Empty)
            throw new ArgumentException("El actor y el evento de seguridad son obligatorios.");
        if (!Enum.IsDefined(action)) throw new ArgumentOutOfRangeException(nameof(action));
        if (previousStartDate.HasValue != previousEndDate.HasValue ||
            (action == CoverageChangeAction.DatesChanged && !previousStartDate.HasValue) ||
            (action == CoverageChangeAction.Created && previousStartDate.HasValue))
            throw new ArgumentException("Las fechas anteriores no corresponden a la acción.");
        return new CoverageChange
        {
            Id = Guid.NewGuid(),
            CoverageId = coverage.Id,
            ActorAccountId = actorAccountId,
            SecurityEventId = securityEventId,
            OccurredAtUtc = occurredAtUtc.ToUniversalTime(),
            Action = action,
            PreviousStartDate = previousStartDate,
            PreviousEndDate = previousEndDate,
            NewStartDate = coverage.StartDate,
            NewEndDate = coverage.EndDate,
        };
    }
}

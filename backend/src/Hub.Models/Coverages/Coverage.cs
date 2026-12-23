namespace Hub.Models.Coverages;

/// <summary>Autorización temporal entre dos coordinaciones del Hub.</summary>
public sealed class Coverage
{
    private Coverage() { }

    public Coverage(Guid coveredAccountId, Guid delegateAccountId, Guid createdByAccountId,
        DateOnly startDate, DateOnly endDate, DateTimeOffset createdAtUtc)
    {
        if (coveredAccountId == Guid.Empty || delegateAccountId == Guid.Empty || createdByAccountId == Guid.Empty)
            throw new ArgumentException("Las cuentas de la cobertura son obligatorias.");
        if (coveredAccountId == delegateAccountId)
            throw new ArgumentException("La persona delegada debe ser diferente de la coordinación cubierta.");
        ValidateDates(startDate, endDate);
        Id = Guid.NewGuid();
        CoveredAccountId = coveredAccountId;
        DelegateAccountId = delegateAccountId;
        CreatedByAccountId = createdByAccountId;
        StartDate = startDate;
        EndDate = endDate;
        CreatedAtUtc = createdAtUtc.ToUniversalTime();
    }

    public Guid Id { get; private set; }
    public Guid CoveredAccountId { get; private set; }
    public Guid DelegateAccountId { get; private set; }
    public Guid CreatedByAccountId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }
    public Guid? RevokedByAccountId { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void ChangeDates(DateOnly startDate, DateOnly endDate)
    {
        EnsureNotRevoked();
        ValidateDates(startDate, endDate);
        StartDate = startDate;
        EndDate = endDate;
    }

    public void Revoke(Guid actorAccountId, DateTimeOffset occurredAtUtc)
    {
        EnsureNotRevoked();
        if (actorAccountId == Guid.Empty) throw new ArgumentException("El actor de la revocación es obligatorio.", nameof(actorAccountId));
        RevokedByAccountId = actorAccountId;
        RevokedAtUtc = occurredAtUtc.ToUniversalTime();
    }

    private void EnsureNotRevoked()
    {
        if (RevokedAtUtc.HasValue) throw new InvalidOperationException("La cobertura revocada no se puede modificar.");
    }

    private static void ValidateDates(DateOnly startDate, DateOnly endDate)
    {
        if (startDate > endDate) throw new ArgumentException("La fecha inicial no puede ser posterior a la final.");
    }
}

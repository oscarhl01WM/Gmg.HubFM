namespace Hub.Business.Sync;

public enum SyncExecutionStatus
{
    Pending,
    Running,
    Completed,
    Partial,
    Failed
}

/// <summary>Conteos excluyentes por negocio clasificado, no un total estimado.</summary>
public sealed record SyncCounts
{
    public SyncCounts(int created, int contactUpdated, int unchanged, int failed)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(created);
        ArgumentOutOfRangeException.ThrowIfNegative(contactUpdated);
        ArgumentOutOfRangeException.ThrowIfNegative(unchanged);
        ArgumentOutOfRangeException.ThrowIfNegative(failed);
        Created = created;
        ContactUpdated = contactUpdated;
        Unchanged = unchanged;
        Failed = failed;
    }

    public int Created { get; }
    public int ContactUpdated { get; }
    public int Unchanged { get; }
    public int Failed { get; }
}

/// <summary>Estado lógico de una ejecución; no proporciona exclusión entre instancias.</summary>
public sealed class SyncExecution
{
    public SyncExecutionStatus Status { get; private set; } = SyncExecutionStatus.Pending;
    public SyncCounts Counts { get; private set; } = new(0, 0, 0, 0);

    public void Start()
    {
        if (Status != SyncExecutionStatus.Pending)
        {
            throw new InvalidOperationException("Solo se puede iniciar una ejecución pendiente.");
        }

        Status = SyncExecutionStatus.Running;
    }

    public void Finish(bool readComplete, SyncCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        if (Status != SyncExecutionStatus.Running)
        {
            throw new InvalidOperationException("Solo se puede finalizar una ejecución en curso.");
        }

        Counts = counts;
        var hasSuccess = counts.Created > 0 || counts.ContactUpdated > 0 || counts.Unchanged > 0;
        Status = readComplete && counts.Failed == 0
            ? SyncExecutionStatus.Completed
            : hasSuccess ? SyncExecutionStatus.Partial : SyncExecutionStatus.Failed;
    }
}

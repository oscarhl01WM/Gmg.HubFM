namespace Hub.Models.Students;

public enum StudentSyncRunStatus { Pending, Running, Completed, Partial, Failed }

/// <summary>Resultado persistido de una ejecución; no contiene datos de perfil CRM.</summary>
public sealed class StudentSyncRun
{
    private StudentSyncRun() { }

    public StudentSyncRun(Guid id, Guid actorId, DateTimeOffset startedAtUtc)
    {
        if (id == Guid.Empty || actorId == Guid.Empty) throw new ArgumentException("La ejecución requiere identificadores válidos.");
        Id = id;
        ActorId = actorId;
        StartedAtUtc = startedAtUtc;
        Status = StudentSyncRunStatus.Pending;
    }

    public Guid Id { get; private set; }
    public Guid ActorId { get; private set; }
    public StudentSyncRunStatus Status { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? FinishedAtUtc { get; private set; }
    public int Created { get; private set; }
    public int ContactUpdated { get; private set; }
    public int Unchanged { get; private set; }
    public int Failed { get; private set; }

    public void Start()
    {
        if (Status != StudentSyncRunStatus.Pending) throw new InvalidOperationException("La ejecución no está pendiente.");
        Status = StudentSyncRunStatus.Running;
    }

    public void CountCreated() { EnsureRunning(); Created++; }
    public void CountContactUpdated() { EnsureRunning(); ContactUpdated++; }
    public void CountUnchanged() { EnsureRunning(); Unchanged++; }
    public void CountFailed() { EnsureRunning(); Failed++; }

    public void Finish(bool completed, DateTimeOffset finishedAtUtc)
    {
        if (Status is not (StudentSyncRunStatus.Pending or StudentSyncRunStatus.Running))
            throw new InvalidOperationException("La ejecución ya finalizó.");
        var anySuccess = Created > 0 || ContactUpdated > 0 || Unchanged > 0;
        Status = completed && Failed == 0 ? StudentSyncRunStatus.Completed : anySuccess ? StudentSyncRunStatus.Partial : StudentSyncRunStatus.Failed;
        FinishedAtUtc = finishedAtUtc;
    }

    private void EnsureRunning()
    {
        if (Status != StudentSyncRunStatus.Running) throw new InvalidOperationException("La ejecución no está en curso.");
    }
}

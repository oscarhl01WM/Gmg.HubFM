using System.Data;
using Hub.Business.Students;
using Hub.Business.Sync;
using Hub.Models.Enums;
using Hub.Models.Students;
using Hub.Repositories.Persistence;
using Hub.Repositories.Students;
using Microsoft.EntityFrameworkCore;

namespace Hub.Api.Students;

/// <summary>Confirma autorización, cambio de identidad y conteo en la misma transacción.</summary>
public sealed class SqlLocalStudentSyncStore(HubDbContext db, Guid runId, TimeProvider clock) : ILocalStudentSyncStore
{
    public async Task<bool> ProcessAsync(LocalSyncItem item, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await SqlStudentSyncLock.EnsureHeldAsync(db, cancellationToken);
        var run = await db.StudentSyncRuns.SingleAsync(x => x.Id == runId, cancellationToken);
        if (!await IsAuthorizedAsync(run.ActorId, cancellationToken)) return false;

        var outcome = item.Eligible
            ? await new SyncStudentIdentityService(new StudentRepository(db))
                .SynchronizeAsync(item.DealId, [item.ContactId], cancellationToken)
            : StudentSyncOutcome.Failed;
        switch (outcome)
        {
            case StudentSyncOutcome.Created: run.CountCreated(); break;
            case StudentSyncOutcome.ContactUpdated: run.CountContactUpdated(); break;
            case StudentSyncOutcome.Unchanged: run.CountUnchanged(); break;
            default: run.CountFailed(); break;
        }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task CompleteAsync(CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await SqlStudentSyncLock.EnsureHeldAsync(db, cancellationToken);
        var run = await db.StudentSyncRuns.SingleAsync(x => x.Id == runId, cancellationToken);
        var authorized = await IsAuthorizedAsync(run.ActorId, cancellationToken);
        run.Finish(authorized, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task FailAsync(CancellationToken cancellationToken)
    {
        // Una transacción fallida pudo dejar cambios rastreados que no llegaron a confirmarse.
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await SqlStudentSyncLock.EnsureHeldAsync(db, cancellationToken);
        var run = await db.StudentSyncRuns.SingleAsync(x => x.Id == runId, cancellationToken);
        if (run.Status is not (StudentSyncRunStatus.Pending or StudentSyncRunStatus.Running)) return;
        run.Finish(false, clock.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<bool> IsAuthorizedAsync(Guid actorId, CancellationToken cancellationToken)
    {
        var actor = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == actorId, cancellationToken);
        return actor is { Status: UserAccountStatus.Active, Role: UserRole.SuperAdmin };
    }
}

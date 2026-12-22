using System.Data;
using Hub.Business.Students;
using Hub.Models.Students;
using Hub.Repositories.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Hub.Repositories.Students;

/// <summary>Guarda la identidad por negocio sin conservar datos de perfil.</summary>
public sealed class StudentRepository(HubDbContext db) : IStudentIdentityRepository, IStudentIdentityLookup, IStudentDirectoryRepository
{
    private const int MaxExternalIdLength = 450;

    public async Task<IReadOnlyList<StudentReference>> ListAsync(CancellationToken cancellationToken) =>
        await db.Students.AsNoTracking().OrderBy(student => student.Id)
            .Select(student => new StudentReference(student.Id, student.HubspotDealId, student.HubspotContactId))
            .ToListAsync(cancellationToken);

    public async Task<StudentReference?> FindAsync(Guid studentId, CancellationToken cancellationToken) =>
        await db.Students.AsNoTracking().Where(student => student.Id == studentId)
            .Select(student => new StudentReference(student.Id, student.HubspotDealId, student.HubspotContactId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<StudentIdentity?> FindByDealIdAsync(string hubspotDealId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hubspotDealId);
        if (hubspotDealId.Length > MaxExternalIdLength) return null;
        var student = await db.Students.AsNoTracking()
            .SingleOrDefaultAsync(x => x.HubspotDealId == hubspotDealId, cancellationToken);
        return student is null || !string.Equals(student.HubspotDealId, hubspotDealId, StringComparison.Ordinal)
            ? null : new StudentIdentity(student.HubspotDealId, student.HubspotContactId);
    }

    public async Task<StudentIdentity?> FindByStudentIdAsync(string studentId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(studentId, out var id) || id == Guid.Empty) return null;
        var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return student is null ? null : new StudentIdentity(student.HubspotDealId, student.HubspotContactId);
    }

    public async Task<StudentSyncOutcome> SynchronizeAsync(StudentIdentity identity, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(identity);
        if (identity.HubspotDealId.Length > MaxExternalIdLength || identity.HubspotContactId.Length > MaxExternalIdLength)
            return StudentSyncOutcome.Failed;

        if (db.Database.CurrentTransaction is not null)
        {
            if (db.Database.CurrentTransaction.GetDbTransaction().IsolationLevel != IsolationLevel.Serializable)
                throw new InvalidOperationException("La sincronización requiere una transacción serializable.");
            return await SynchronizeWithinTransactionAsync(identity, cancellationToken);
        }

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                // La transacción serializable protege también el rango cuando todavía no existe el negocio.
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
                var result = await SynchronizeWithinTransactionAsync(identity, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch (Exception error) when (attempt < 3 && IsDeadlock(error) && !cancellationToken.IsCancellationRequested)
            {
                // SQL Server puede abortar una de las transacciones serializables; repetir desde la lectura.
            }
        }
    }

    private async Task<StudentSyncOutcome> SynchronizeWithinTransactionAsync(StudentIdentity identity, CancellationToken cancellationToken)
    {
        var existing = await db.Students.AsNoTracking()
            .SingleOrDefaultAsync(x => x.HubspotDealId == identity.HubspotDealId, cancellationToken);
        if (existing is null)
        {
            var inserted = new StudentRecord(Guid.NewGuid(), identity.HubspotDealId, identity.HubspotContactId);
            try
            {
                db.Students.Add(inserted);
                await db.SaveChangesAsync(cancellationToken);
                return StudentSyncOutcome.Created;
            }
            finally { db.Entry(inserted).State = EntityState.Detached; }
        }
        // SQL Server puede comparar espacios finales como iguales; no asociar otra identidad.
        if (!string.Equals(existing.HubspotDealId, identity.HubspotDealId, StringComparison.Ordinal))
            return StudentSyncOutcome.Failed;
        if (string.Equals(existing.HubspotContactId, identity.HubspotContactId, StringComparison.Ordinal))
            return StudentSyncOutcome.Unchanged;
        await db.Students.Where(x => x.Id == existing.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.HubspotContactId, identity.HubspotContactId), cancellationToken);
        return StudentSyncOutcome.ContactUpdated;
    }

    private static bool IsDeadlock(Exception error) => error switch
    {
        SqlException sql => sql.Number == 1205,
        DbUpdateException { InnerException: SqlException sql } => sql.Number == 1205,
        _ => false
    };
}

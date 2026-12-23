using System.Data;
using Hub.Business.Coverages;
using Hub.Repositories.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hub.Repositories.Coverages;

public sealed class CoverageUnitOfWork(HubDbContext db) : ICoverageUnitOfWork
{
    public async Task<CoverageResult<T>> ExecuteAsync<T>(Func<CancellationToken, Task<CoverageResult<T>>> operation,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var result = await operation(cancellationToken);
            if (result.Code != CoverageResultCode.Success)
            {
                await transaction.RollbackAsync(cancellationToken);
                db.ChangeTracker.Clear();
                return result;
            }
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            return CoverageResult<T>.Failure(CoverageResultCode.Conflict, "La cobertura cambió. Actualiza y revisa antes de guardar.");
        }
        catch (Exception ex) when (IsDeadlock(ex))
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            return CoverageResult<T>.Failure(CoverageResultCode.Conflict, "Ocurrió un cambio simultáneo. Actualiza e inténtalo de nuevo.");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            throw;
        }
    }

    private static bool IsDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 }) return true;
        }
        return false;
    }
}

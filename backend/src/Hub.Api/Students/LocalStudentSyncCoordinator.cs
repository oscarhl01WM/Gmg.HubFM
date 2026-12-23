using System.Data;
using Hub.Business.Sync;
using Hub.Models.Students;
using Hub.Repositories.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hub.Api.Students;

public enum LocalStartStatus { Started, AlreadyRunning, Unavailable }
public sealed record LocalStartResult(LocalStartStatus Status, Guid? ExecutionId);
public sealed record LocalSyncCounts(int Created, int ContactUpdated, int Unchanged, int Failed);
public sealed record LocalSyncExecution(Guid ExecutionId, string Status, DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt, LocalSyncCounts Counts);

/// <summary>Coordina una ejecución local con exclusión compartida mediante SQL Server.</summary>
public sealed class LocalStudentSyncCoordinator(
    IConfiguration configuration, ILocalSyncBatchProcess source, IHostApplicationLifetime lifetime,
    ILogger<LocalStudentSyncCoordinator> logger)
{
    public async Task<LocalStartResult> StartAsync(Guid actorId, CancellationToken cancellationToken)
    {
        if (actorId == Guid.Empty || !source.IsAvailable) return new(LocalStartStatus.Unavailable, null);
        SqlConnection? connection = null;
        var transferConnection = false;
        try
        {
            connection = CreateConnection();
            await connection.OpenAsync(cancellationToken);
            if (!await TryAcquireAsync(connection, cancellationToken)) return new(LocalStartStatus.AlreadyRunning, null);
            Guid runId;
            await using (var db = CreateContext(connection))
            {
                await RecoverAbandonedAsync(db, cancellationToken);
                await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
                await SqlStudentSyncLock.EnsureHeldAsync(db, cancellationToken);
                var run = new StudentSyncRun(Guid.NewGuid(), actorId, DateTimeOffset.UtcNow);
                run.Start();
                db.StudentSyncRuns.Add(run);
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                runId = run.Id;
            }
            var ownedConnection = connection;
            _ = Task.Run(() => ExecuteAsync(ownedConnection, runId), CancellationToken.None);
            transferConnection = true;
            return new(LocalStartStatus.Started, runId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception) { return new(LocalStartStatus.Unavailable, null); }
        finally
        {
            if (!transferConnection && connection is not null) await ReleaseAsync(connection);
        }
    }

    public Task<LocalSyncExecution?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        FindAsync(id, cancellationToken);

    public Task<LocalSyncExecution?> GetLatestAsync(CancellationToken cancellationToken) =>
        FindAsync(null, cancellationToken);

    private async Task<LocalSyncExecution?> FindAsync(Guid? id, CancellationToken cancellationToken)
    {
        // Si el proceso terminó inesperadamente, el bloqueo se liberó y podemos cerrar su ejecución.
        await using (var connection = CreateConnection())
        {
            await connection.OpenAsync(cancellationToken);
            if (await TryAcquireAsync(connection, cancellationToken))
            {
                try
                {
                    await using var recoveryDb = CreateContext(connection);
                    await RecoverAbandonedAsync(recoveryDb, cancellationToken);
                }
                finally { await ReleaseLockAsync(connection); }
            }
            await using var db = CreateContext(connection);
            var query = db.StudentSyncRuns.AsNoTracking();
            var run = id is null
                ? await query.OrderByDescending(x => x.StartedAtUtc).FirstOrDefaultAsync(cancellationToken)
                : await query.SingleOrDefaultAsync(x => x.Id == id.Value, cancellationToken);
            return run is null ? null : new LocalSyncExecution(run.Id, run.Status.ToString().ToLowerInvariant(),
                run.StartedAtUtc, run.FinishedAtUtc, new(run.Created, run.ContactUpdated, run.Unchanged, run.Failed));
        }
    }

    private async Task ExecuteAsync(SqlConnection connection, Guid runId)
    {
        try
        {
            await using var db = CreateContext(connection);
            var store = new SqlLocalStudentSyncStore(db, runId, TimeProvider.System);
            await new LocalStudentSyncProcessor(source, store,
                () => logger.LogWarning("La sincronización {ExecutionId} se interrumpió o no pudo completarse.", runId))
                .RunAsync(lifetime.ApplicationStopping);
        }
        catch (Exception)
        {
            // No registrar respuestas CRM, credenciales ni detalles de la conexión.
            logger.LogWarning("La sincronización {ExecutionId} requiere recuperación.", runId);
        }
        finally { await ReleaseAsync(connection); }
    }

    private SqlConnection CreateConnection()
    {
        var connectionString = configuration.GetConnectionString("Hub");
        if (string.IsNullOrWhiteSpace(connectionString)) throw new InvalidOperationException("Falta la conexión del Hub.");
        return new SqlConnection(connectionString);
    }

    private static HubDbContext CreateContext(SqlConnection connection) => new(new DbContextOptionsBuilder<HubDbContext>()
        .UseSqlServer(connection).Options);

    private static async Task RecoverAbandonedAsync(HubDbContext db, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        await SqlStudentSyncLock.EnsureHeldAsync(db, cancellationToken);
        var abandoned = await db.StudentSyncRuns
            .Where(x => x.Status == StudentSyncRunStatus.Pending || x.Status == StudentSyncRunStatus.Running)
            .ToListAsync(cancellationToken);
        foreach (var run in abandoned) run.Finish(false, DateTimeOffset.UtcNow);
        if (abandoned.Count > 0) await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task<bool> TryAcquireAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock @Resource = @resource, @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0; SELECT @result;";
        command.Parameters.Add("@resource", SqlDbType.NVarChar, 255).Value = SqlStudentSyncLock.Resource;
        var result = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        if (result == -1) return false;
        if (result < 0) throw new InvalidOperationException("No fue posible adquirir la exclusión de sincronización.");
        return true;
    }

    private static async Task ReleaseLockAsync(SqlConnection connection)
    {
        if (connection.State != ConnectionState.Open) return;
        try
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "EXEC sys.sp_releaseapplock @Resource = @resource, @LockOwner = 'Session';";
            command.Parameters.Add("@resource", SqlDbType.NVarChar, 255).Value = SqlStudentSyncLock.Resource;
            await command.ExecuteNonQueryAsync();
        }
        catch (SqlException) { /* La desconexión también libera el bloqueo. */ }
        catch (InvalidOperationException) { }
    }

    private static async Task ReleaseAsync(SqlConnection connection)
    {
        await ReleaseLockAsync(connection);
        await connection.DisposeAsync();
    }
}

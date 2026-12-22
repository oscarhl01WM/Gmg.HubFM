using System.Data;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Hub.Api.Students;

/// <summary>Comprueba la exclusión dentro de la misma transacción que aplicará cambios.</summary>
public static class SqlStudentSyncLock
{
    public const string Resource = "HubFM:HUB01:StudentSync";

    public static async Task EnsureHeldAsync(HubDbContext db, CancellationToken cancellationToken)
    {
        var transaction = db.Database.CurrentTransaction ?? throw new InvalidOperationException("Se requiere una transacción activa.");
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open) throw new InvalidOperationException("Se perdió la conexión de sincronización.");
        await using var command = connection.CreateCommand();
        command.Transaction = transaction.GetDbTransaction();
        command.CommandText = "SELECT APPLOCK_MODE('public', @resource, 'Session');";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@resource";
        parameter.DbType = DbType.String;
        parameter.Size = 255;
        parameter.Value = Resource;
        command.Parameters.Add(parameter);
        var mode = await command.ExecuteScalarAsync(cancellationToken) as string;
        if (!string.Equals(mode, "Exclusive", StringComparison.Ordinal))
            throw new InvalidOperationException("Se perdió la exclusión de sincronización.");
    }
}

using Hub.Business.ActivityTypes;
using System.Text.Json;
using Hub.Models.ActivityTypes;
using Hub.Repositories.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Hub.Repositories.ActivityTypes;

/// <summary>Persiste cada tipo y sus reservas en una única operación de escritura.</summary>
public sealed class ActivityTypeRepository(HubDbContext db) : IActivityTypeRepository
{
    public async Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) =>
        await db.ActivityTypes.AsNoTracking().OrderBy(item => item.Name).ToListAsync(cancellationToken);

    public async Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await db.ActivityTypes.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public async Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType,
        IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(activityType);
        ArgumentNullException.ThrowIfNull(remotePropertyInternalNames);
        var reservations = remotePropertyInternalNames
            .Select(name => new RemotePropertyReservation(activityType.Id, name)).ToArray();
        var keys = reservations.Select(item => item.NormalizedInternalName).ToArray();
        if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Length)
            return ActivityTypeWriteResult.DuplicateRemoteProperty;
        EnsureReservationsMatchConfiguration(activityType.SpecialProperties, keys);

        if (await db.ActivityTypes.AsNoTracking().AnyAsync(item => item.NormalizedName == activityType.NormalizedName ||
                item.NormalizedInternalName == activityType.NormalizedInternalName, cancellationToken))
            return ActivityTypeWriteResult.DuplicateType;
        if (keys.Length > 0 && await db.RemotePropertyReservations.AsNoTracking()
                .AnyAsync(item => keys.Contains(item.NormalizedInternalName), cancellationToken))
            return ActivityTypeWriteResult.DuplicateRemoteProperty;

        db.ActivityTypes.Add(activityType);
        db.RemotePropertyReservations.AddRange(reservations);
        try
        {
            // SaveChanges usa una transacción para el conjunto: el índice único resuelve carreras.
            await db.SaveChangesAsync(cancellationToken);
            return ActivityTypeWriteResult.Saved;
        }
        catch (DbUpdateException error) when (UniqueConflict(error) is { } conflict)
        {
            return conflict;
        }
        finally
        {
            db.Entry(activityType).State = EntityState.Detached;
            foreach (var reservation in reservations) db.Entry(reservation).State = EntityState.Detached;
        }
    }

    public async Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(activityType);
        ArgumentNullException.ThrowIfNull(expectedVersion);
        var entry = db.ActivityTypes.Attach(activityType);
        entry.State = EntityState.Modified;
        entry.Property(item => item.Version).OriginalValue = expectedVersion;
        entry.Property(item => item.Version).IsModified = false;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return ActivityTypeWriteResult.Saved;
        }
        catch (DbUpdateConcurrencyException) { return ActivityTypeWriteResult.VersionConflict; }
        catch (DbUpdateException error) when (UniqueConflict(error) is { } conflict) { return conflict; }
        finally { entry.State = EntityState.Detached; }
    }

    private static ActivityTypeWriteResult? UniqueConflict(DbUpdateException error)
    {
        if (error.InnerException is not SqlException { Number: 2601 or 2627 } sql) return null;
        if (sql.Message.Contains("PK_REMOTE_PROPERTY_RESERVATION", StringComparison.Ordinal))
            return ActivityTypeWriteResult.DuplicateRemoteProperty;
        if (sql.Message.Contains("UX_ACTIVITY_TYPE_NormalizedName", StringComparison.Ordinal) ||
            sql.Message.Contains("UX_ACTIVITY_TYPE_NormalizedInternalName", StringComparison.Ordinal))
            return ActivityTypeWriteResult.DuplicateType;
        return null;
    }

    private static void EnsureReservationsMatchConfiguration(string json, IReadOnlyCollection<string> keys)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new ArgumentException("La configuración de propiedades no es válida.", nameof(json));
        var configured = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in document.RootElement.EnumerateArray())
        {
            if (property.ValueKind != JsonValueKind.Object || !property.TryGetProperty("isLocal", out var local) ||
                local.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                throw new ArgumentException("La configuración de propiedades no es válida.", nameof(json));
            if (local.GetBoolean()) continue;
            if (!property.TryGetProperty("internalName", out var name) || name.ValueKind != JsonValueKind.String ||
                string.IsNullOrWhiteSpace(name.GetString()) || !configured.Add(ActivityType.NormalizeName(name.GetString()!)))
                throw new ArgumentException("La configuración de propiedades no es válida.", nameof(json));
        }
        if (!configured.SetEquals(keys))
            throw new ArgumentException("Las reservas no corresponden a las propiedades configuradas.", nameof(keys));
    }
}

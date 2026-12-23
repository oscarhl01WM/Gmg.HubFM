using Hub.Models.Students;

namespace Hub.Business.Students;

public sealed record StudentProfile(string? FirstName, string? LastName, string? Identification,
    string? Email, string? Phone, string? Specialty, string? CoordinatorEmail, bool? CoordinatorActive,
    string? CoordinatorName = null, string? CoordinatorId = null);

/// <summary>Identidad de owner de HubSpot disponible únicamente dentro del servidor.</summary>
public sealed record StudentOwner(string Id, string? Name, string? Email);

public interface IStudentOwnerLookup
{
    Task<StudentOwner?> FindByEmailAsync(string email, CancellationToken cancellationToken);
}

public sealed record StudentReference(Guid Id, string HubspotDealId, string HubspotContactId);

/// <summary>Identidades locales necesarias para consulta de estudiantes.</summary>
public interface IStudentDirectoryRepository
{
    Task<IReadOnlyList<StudentReference>> ListAsync(CancellationToken cancellationToken);
    Task<StudentReference?> FindAsync(Guid studentId, CancellationToken cancellationToken);
}

/// <summary>Estado vigente del negocio en CRM; no conserva copias locales.</summary>
public interface IStudentStateReader
{
    Task<string?> ReadStateAsync(string hubspotDealId, CancellationToken cancellationToken);

    async Task<IReadOnlyDictionary<string, string?>> ReadStatesAsync(IReadOnlyList<string> hubspotDealIds,
        CancellationToken cancellationToken)
    {
        var states = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var id in hubspotDealIds.Distinct(StringComparer.Ordinal))
            states[id] = await ReadStateAsync(id, cancellationToken);
        return states;
    }
}

/// <summary>La autorización corresponde al caso de uso, no al proveedor de perfil.</summary>
public interface IStudentProfileReader
{
    Task<StudentProfile> ReadAsync(string hubspotDealId, string hubspotContactId,
        CancellationToken cancellationToken);
}

/// <summary>La identidad local y la autorización se resuelven por solicitud.</summary>
public interface IStudentIdentityLookup
{
    Task<StudentIdentity?> FindByStudentIdAsync(string studentId, CancellationToken cancellationToken);
}

public interface IStudentProfileAccess
{
    Task<bool> CanReadAsync(string actorId, string studentId, CancellationToken cancellationToken);
    Task<string?> GetUsernameAsync(string actorId, CancellationToken cancellationToken);
    Task<int> CountMatchingAccountsAsync(string email, CancellationToken cancellationToken);
}

/// <summary>La implementación debe garantizar atomicidad e idempotencia por negocio.</summary>
public interface IStudentIdentityRepository
{
    Task<StudentIdentity?> FindByDealIdAsync(string hubspotDealId, CancellationToken cancellationToken);

    /// <summary>Crear o cambiar solo el contacto de forma atómica; no escribir si no cambió.</summary>
    Task<StudentSyncOutcome> SynchronizeAsync(StudentIdentity identity, CancellationToken cancellationToken);
}

public enum StudentSyncOutcome
{
    Created,
    ContactUpdated,
    Unchanged,
    Failed
}

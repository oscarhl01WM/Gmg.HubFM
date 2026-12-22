using Hub.Models.Students;

namespace Hub.Business.Students;

public sealed record StudentProfile(string? FirstName, string? Identification, string? Specialty,
    string? CoordinatorEmail, bool? CoordinatorActive);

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

/// <summary>La persistencia definitiva y las garantías concurrentes requieren aprobación.</summary>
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

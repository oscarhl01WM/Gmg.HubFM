using Hub.Models.Enums;

namespace Hub.Business.Students;

public sealed record StudentDirectoryItem(Guid Id, string? Name, string? Identification,
    string? Specialty, string? Coordination);
public sealed record StudentDirectoryPage(IReadOnlyList<StudentDirectoryItem> Items, int Page, int TotalPages, int Total);

/// <summary>Consulta identidades locales y datos CRM vigentes con acceso de lectura por registro.</summary>
public sealed class StudentDirectoryService(IStudentDirectoryRepository students, IStudentStateReader states,
    IStudentProfileReader profiles)
{
    private const int PageSize = 20;
    private const int MaxConcurrentReads = 4;
    private static readonly HashSet<string> AllowedStates = new(StringComparer.Ordinal)
        { "Activo", "Egresado", "Excluido", "Retiro voluntario" };

    public async Task<StudentDirectoryPage> ListAsync(UserRole role, string state, int page, CancellationToken cancellationToken)
    {
        if (!AllowedStates.Contains(state)) throw new ArgumentException("Estado inválido.", nameof(state));
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        EnsureRole(role);
        var references = await students.ListAsync(cancellationToken);
        foreach (var reference in references) EnsureAuthorized(role, reference.Id);
        var currentStates = await states.ReadStatesAsync(references.Select(reference => reference.HubspotDealId).ToArray(), cancellationToken);
        var filtered = references.Where(reference => currentStates.TryGetValue(reference.HubspotDealId, out var current)
            && string.Equals(current, state, StringComparison.Ordinal)).ToArray();
        var totalPages = (int)Math.Ceiling((double)filtered.Length / PageSize);
        var offset = (long)(page - 1) * PageSize;
        var pageItems = offset >= filtered.Length ? [] : filtered.Skip((int)offset).Take(PageSize).ToArray();
        var result = new StudentDirectoryItem[pageItems.Length];
        await Parallel.ForEachAsync(Enumerable.Range(0, pageItems.Length),
            new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentReads, CancellationToken = cancellationToken },
            async (index, token) => result[index] = await ReadAsync(role, pageItems[index], token));
        return new(result, page, totalPages, filtered.Length);
    }

    public async Task<StudentDirectoryItem?> GetAsync(UserRole role, Guid studentId, CancellationToken cancellationToken)
    {
        EnsureAuthorized(role, studentId);
        var reference = await students.FindAsync(studentId, cancellationToken);
        if (reference is null || await states.ReadStateAsync(reference.HubspotDealId, cancellationToken) is null) return null;
        return await ReadAsync(role, reference, cancellationToken);
    }

    private async Task<StudentDirectoryItem> ReadAsync(UserRole role, StudentReference student, CancellationToken cancellationToken)
    {
        EnsureAuthorized(role, student.Id);
        var profile = await profiles.ReadAsync(student.HubspotDealId, student.HubspotContactId, cancellationToken);
        return new(student.Id, profile.FirstName, profile.Identification, profile.Specialty,
            profile.CoordinatorName ?? profile.CoordinatorEmail);
    }

    // ACC-02 y ACC-03 permiten a ambos roles consultar cualquier estudiante.
    private static void EnsureAuthorized(UserRole role, Guid studentId)
    {
        EnsureRole(role);
        if (studentId == Guid.Empty) throw new UnauthorizedAccessException();
    }

    private static void EnsureRole(UserRole role)
    {
        if (role is not (UserRole.SuperAdmin or UserRole.Coordination)) throw new UnauthorizedAccessException();
    }
}

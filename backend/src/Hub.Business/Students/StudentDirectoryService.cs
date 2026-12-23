using Hub.Business.Authorization;

namespace Hub.Business.Students;

public sealed record StudentDirectoryItem(Guid Id, string? Name, string? Identification,
    string? Specialty, string? Coordination);
public sealed record StudentDirectoryPage(IReadOnlyList<StudentDirectoryItem> Items, int Page, int TotalPages, int Total);

/// <summary>Consulta identidades locales y datos CRM vigentes con acceso de lectura por registro.</summary>
public sealed class StudentDirectoryService(
    IStudentDirectoryRepository students,
    IStudentStateReader states,
    IStudentProfileReader profiles,
    BusinessAuthorizationService authorization,
    BusinessBatchAuthorizationService batchAuthorization)
{
    private const int PageSize = 20;
    private const int MaxConcurrentReads = 4;
    private static readonly HashSet<string> AllowedStates = new(StringComparer.Ordinal)
        { "Activo", "Egresado", "Excluido", "Retiro voluntario" };

    public async Task<StudentDirectoryPage> ListAsync(Guid actorId, string state, int page, CancellationToken cancellationToken)
    {
        if (!AllowedStates.Contains(state)) throw new ArgumentException("Estado inválido.", nameof(state));
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        var references = await students.ListAsync(cancellationToken);
        var authorizationResults = await batchAuthorization.AuthorizeAsync(references.Select(reference =>
            new BusinessAuthorizationContext(actorId, ProtectedBusinessAction.Read, reference.Id,
                BusinessLifecycleState.Unknown, null, null, "Student")), cancellationToken);
        var readableIds = authorizationResults.Where(result => result.Decision.Allowed)
            .Select(result => result.BusinessId).ToHashSet();
        var readableReferences = references.Where(reference => readableIds.Contains(reference.Id)).ToArray();
        if (readableReferences.Length == 0)
            return new([], page, 0, 0);

        var currentStates = await states.ReadStatesAsync(readableReferences.Select(reference => reference.HubspotDealId).ToArray(), cancellationToken);
        var filtered = readableReferences.Where(reference => currentStates.TryGetValue(reference.HubspotDealId, out var current)
            && string.Equals(current, state, StringComparison.Ordinal)).ToArray();
        var totalPages = (int)Math.Ceiling((double)filtered.Length / PageSize);
        var offset = (long)(page - 1) * PageSize;
        var pageItems = offset >= filtered.Length ? [] : filtered.Skip((int)offset).Take(PageSize).ToArray();
        var result = new StudentDirectoryItem[pageItems.Length];
        await Parallel.ForEachAsync(Enumerable.Range(0, pageItems.Length),
            new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentReads, CancellationToken = cancellationToken },
            async (index, token) => result[index] = await ReadAsync(pageItems[index], token));
        return new(result, page, totalPages, filtered.Length);
    }

    public async Task<StudentDirectoryItem?> GetAsync(Guid actorId, Guid studentId, CancellationToken cancellationToken)
    {
        var decision = await authorization.AuthorizeAsync(new BusinessAuthorizationContext(actorId,
            ProtectedBusinessAction.Read, studentId, BusinessLifecycleState.Unknown, null, null, "Student"), cancellationToken);
        if (!decision.Allowed) throw new UnauthorizedAccessException();
        var reference = await students.FindAsync(studentId, cancellationToken);
        if (reference is null || await states.ReadStateAsync(reference.HubspotDealId, cancellationToken) is null) return null;
        return await ReadAsync(reference, cancellationToken);
    }

    private async Task<StudentDirectoryItem> ReadAsync(StudentReference student, CancellationToken cancellationToken)
    {
        var profile = await profiles.ReadAsync(student.HubspotDealId, student.HubspotContactId, cancellationToken);
        return new(student.Id, profile.FirstName, profile.Identification, profile.Specialty,
            profile.CoordinatorName ?? profile.CoordinatorEmail);
    }

}

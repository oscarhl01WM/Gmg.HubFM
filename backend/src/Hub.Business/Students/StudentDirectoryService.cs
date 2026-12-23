using System.Reflection;
using Hub.Business.Authorization;
using Hub.Models.Enums;

namespace Hub.Business.Students;

public sealed record StudentDirectoryItem(Guid Id, string? Name, string? Identification,
    string? Specialty, string? Coordination);
public sealed record StudentProfileItem(Guid Id, string? Name, string? Identification,
    string? Specialty, string? Coordination, string? Email, string? Phone);
public sealed record StudentDirectoryPage(IReadOnlyList<StudentDirectoryItem> Items, int Page, int TotalPages,
    int Total, IReadOnlyList<string> CoordinationOptions, string? SelectedCoordination);

/// <summary>Consulta identidades locales y datos CRM vigentes con acceso de lectura por registro.</summary>
public sealed class StudentDirectoryService(
    IStudentDirectoryRepository students,
    IStudentStateReader states,
    IStudentProfileReader profiles,
    IStudentOwnerLookup owners,
    BusinessAuthorizationService authorization,
    BusinessBatchAuthorizationService batchAuthorization)
{
    private const int PageSize = 20;
    private const int MaxConcurrentReads = 4;
    private static readonly HashSet<string> AllowedStates = new(StringComparer.Ordinal)
        { "Activo", "Egresado", "Excluido", "Retiro voluntario" };
    private static readonly IReadOnlyDictionary<string, PropertyInfo> TextFilterColumns = typeof(StudentDirectoryItem)
        .GetProperties(BindingFlags.Instance | BindingFlags.Public)
        .Where(property => property.Name is not (nameof(StudentDirectoryItem.Id) or nameof(StudentDirectoryItem.Coordination))
            && property.PropertyType == typeof(string))
        .ToDictionary(property => char.ToLowerInvariant(property.Name[0]) + property.Name[1..],
            property => property, StringComparer.OrdinalIgnoreCase);

    public async Task<StudentDirectoryPage> ListAsync(Guid actorId, UserRole role, string state, int page,
        IReadOnlyDictionary<string, string>? filters,
        string? coordination, string? authenticatedEmail, CancellationToken cancellationToken)
    {
        if (!AllowedStates.Contains(state)) throw new ArgumentException("Estado inválido.", nameof(state));
        if (page < 1) throw new ArgumentOutOfRangeException(nameof(page));
        var normalizedFilters = NormalizeFilters(filters);

        var references = await students.ListAsync(cancellationToken);
        var authorizationResults = await batchAuthorization.AuthorizeAsync(references.Select(reference =>
            new BusinessAuthorizationContext(actorId, ProtectedBusinessAction.Read, reference.Id,
                BusinessLifecycleState.Unknown, null, null, "Student")), cancellationToken);
        var readableIds = authorizationResults.Where(result => result.Decision.Allowed)
            .Select(result => result.BusinessId).ToHashSet();
        var readableReferences = references.Where(reference => readableIds.Contains(reference.Id)).ToArray();
        if (readableReferences.Length == 0 && references.Count > 0) return new([], page, 0, 0, [], null);
        if (references.Count == 0)
        {
            var decision = await authorization.AuthorizeAsync(new BusinessAuthorizationContext(actorId,
                ProtectedBusinessAction.Read, null, BusinessLifecycleState.Unknown, null, null, "Student"), cancellationToken);
            if (!decision.Allowed) return new([], page, 0, 0, [], null);
        }

        var currentStates = readableReferences.Length == 0
            ? new Dictionary<string, string?>()
            : await states.ReadStatesAsync(readableReferences.Select(reference => reference.HubspotDealId).ToArray(), cancellationToken);
        var activeReferences = readableReferences.Where(reference =>
            currentStates.TryGetValue(reference.HubspotDealId, out var current) && AllowedStates.Contains(current ?? ""))
            .ToArray();

        StudentOwner? sessionOwner = null;
        if (role == UserRole.Coordination)
        {
            if (string.IsNullOrWhiteSpace(authenticatedEmail)) throw Unavailable();
            sessionOwner = await owners.FindByEmailAsync(authenticatedEmail.Trim(), cancellationToken);
            if (sessionOwner is null || string.IsNullOrWhiteSpace(sessionOwner.Id)) throw Unavailable();
        }

        // Profiles are evaluated before paging so search and coordination options cover the full directory.
        var directory = new DirectoryEntry[activeReferences.Length];
        await Parallel.ForEachAsync(Enumerable.Range(0, activeReferences.Length),
            new ParallelOptions { MaxDegreeOfParallelism = MaxConcurrentReads, CancellationToken = cancellationToken },
            async (index, token) =>
            {
                var reference = activeReferences[index];
                var profile = await profiles.ReadDirectoryAsync(reference.HubspotDealId, reference.HubspotContactId, token);
                var currentState = currentStates[reference.HubspotDealId]!;
                directory[index] = new(currentState, profile, ToDirectoryItem(reference.Id, profile), DisplayCoordination(profile));
            });

        var options = directory.Select(entry => entry.CoordinationLabel)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(value => value, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var requestedCoordination = string.IsNullOrWhiteSpace(coordination) ? null : coordination.Trim();
        var defaultCoordination = sessionOwner is null ? null : DisplayOwner(sessionOwner);
        var selectedCoordination = requestedCoordination ?? defaultCoordination;
        if (selectedCoordination is not null && !options.Contains(selectedCoordination, StringComparer.OrdinalIgnoreCase))
        {
            options.Add(selectedCoordination);
            options.Sort(StringComparer.OrdinalIgnoreCase);
        }

        IEnumerable<DirectoryEntry> matching = directory.Where(entry =>
            string.Equals(entry.State, state, StringComparison.Ordinal));
        if (role == UserRole.Coordination && sessionOwner is not null && requestedCoordination is null)
        {
            matching = matching.Where(entry => string.Equals(entry.Profile.CoordinatorId, sessionOwner.Id, StringComparison.Ordinal));
        }
        else if (requestedCoordination is not null)
        {
            matching = matching.Where(entry => string.Equals(entry.CoordinationLabel, requestedCoordination,
                StringComparison.OrdinalIgnoreCase));
        }

        if (normalizedFilters.Count > 0)
            matching = matching.Where(entry => MatchesFilters(entry.Item, normalizedFilters));

        var filtered = matching.Select(entry => entry.Item).ToArray();
        var totalPages = (int)Math.Ceiling((double)filtered.Length / PageSize);
        var offset = (long)(page - 1) * PageSize;
        var items = offset >= filtered.Length ? [] : filtered.Skip((int)offset).Take(PageSize).ToArray();

        return new(items, page, totalPages, filtered.Length, options, selectedCoordination);
    }

    public async Task<StudentProfileItem?> GetAsync(Guid actorId, Guid studentId, CancellationToken cancellationToken)
    {
        var decision = await authorization.AuthorizeAsync(new BusinessAuthorizationContext(actorId,
            ProtectedBusinessAction.Read, studentId, BusinessLifecycleState.Unknown, null, null, "Student"), cancellationToken);
        if (!decision.Allowed) throw new UnauthorizedAccessException();
        var reference = await students.FindAsync(studentId, cancellationToken);
        if (reference is null || await states.ReadStateAsync(reference.HubspotDealId, cancellationToken) is null) return null;
        return ToProfileItem(reference.Id, await ReadProfileAsync(reference, cancellationToken));
    }

    private async Task<StudentProfile> ReadProfileAsync(StudentReference student,
        CancellationToken cancellationToken)
    {
        return await profiles.ReadAsync(student.HubspotDealId, student.HubspotContactId, cancellationToken);
    }

    private static StudentDirectoryItem ToDirectoryItem(Guid id, StudentProfile profile) =>
        new(id, FullName(profile.FirstName, profile.LastName), profile.Identification, profile.Specialty,
            FirstAvailable(profile.CoordinatorName, profile.CoordinatorEmail));

    private static StudentProfileItem ToProfileItem(Guid id, StudentProfile profile) =>
        new(id, FullName(profile.FirstName, profile.LastName), profile.Identification, profile.Specialty,
            FirstAvailable(profile.CoordinatorName, profile.CoordinatorEmail), profile.Email, profile.Phone);

    private static string? FullName(string? firstName, string? lastName)
    {
        var parts = new[] { firstName?.Trim(), lastName?.Trim() }
            .Where(value => !string.IsNullOrWhiteSpace(value));
        var fullName = string.Join(" ", parts);
        return string.IsNullOrEmpty(fullName) ? null : fullName;
    }

    private static string DisplayCoordination(StudentProfile profile) =>
        FirstAvailable(profile.CoordinatorName, profile.CoordinatorEmail) ?? "No disponible";

    private static string DisplayOwner(StudentOwner owner) =>
        FirstAvailable(owner.Name, owner.Email) ?? "No disponible";

    private static string? FirstAvailable(params string?[] values) =>
        values.Select(value => value?.Trim()).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

    private static IReadOnlyDictionary<string, string> NormalizeFilters(
        IReadOnlyDictionary<string, string>? filters)
    {
        if (filters is null || filters.Count == 0) return new Dictionary<string, string>();

        var normalized = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in filters)
        {
            if (!TextFilterColumns.ContainsKey(key))
                throw new ArgumentException("Filtro de columna inválido.", nameof(filters));
            var query = value.Trim();
            if (!string.IsNullOrEmpty(query)) normalized[key] = query;
        }

        return normalized;
    }

    private static bool MatchesFilters(StudentDirectoryItem item, IReadOnlyDictionary<string, string> filters) =>
        filters.All(filter =>
        {
            var value = TextFilterColumns[filter.Key].GetValue(item) as string;
            return value is not null && value.Contains(filter.Value, StringComparison.OrdinalIgnoreCase);
        });

    private static InvalidOperationException Unavailable() =>
        new("No fue posible resolver la coordinación de la cuenta autenticada.");

    private sealed record DirectoryEntry(string State, StudentProfile Profile, StudentDirectoryItem Item,
        string CoordinationLabel);
}

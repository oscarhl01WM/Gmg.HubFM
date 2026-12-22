using Hub.Models.Students;

namespace Hub.Business.Students;

/// <summary>Valida las asociaciones antes de solicitar una operación atómica al repositorio.</summary>
public sealed class SyncStudentIdentityService(IStudentIdentityRepository repository)
{
    public async Task<StudentSyncOutcome> SynchronizeAsync(string? hubspotDealId,
        IEnumerable<string?> contactIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contactIds);
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(hubspotDealId))
        {
            return StudentSyncOutcome.Failed;
        }

        string? contactId = null;
        foreach (var candidate in contactIds)
        {
            if (string.IsNullOrWhiteSpace(candidate) ||
                (contactId is not null && !string.Equals(contactId, candidate, StringComparison.Ordinal)))
            {
                return StudentSyncOutcome.Failed;
            }

            contactId = candidate;
        }

        if (contactId is null)
        {
            return StudentSyncOutcome.Failed;
        }

        return await repository.SynchronizeAsync(new StudentIdentity(hubspotDealId, contactId), cancellationToken);
    }
}

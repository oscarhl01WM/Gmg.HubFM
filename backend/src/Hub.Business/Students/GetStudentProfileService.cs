namespace Hub.Business.Students;

public enum StudentProfileError { Forbidden, NotFound, Unavailable }

/// <summary>Resultado interno; el contrato HTTP debe filtrar los campos autorizados.</summary>
public sealed record GetStudentProfileResult(StudentProfile? Profile, bool CanEditOwnPortfolio, StudentProfileError? Error);

/// <summary>Consulta el perfil vigente después de autorizar cada solicitud.</summary>
public sealed class GetStudentProfileService(
    IStudentProfileAccess access,
    IStudentIdentityLookup identities,
    IStudentProfileReader profiles)
{
    public async Task<GetStudentProfileResult> GetAsync(string actorId, string studentId,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actorId);
        ArgumentException.ThrowIfNullOrWhiteSpace(studentId);
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (!await access.CanReadAsync(actorId, studentId, cancellationToken))
            {
                return new(null, false, StudentProfileError.Forbidden);
            }

            var identity = await identities.FindByStudentIdAsync(studentId, cancellationToken);
            if (identity is null) return new(null, false, StudentProfileError.NotFound);

            var profile = await profiles.ReadAsync(identity.HubspotDealId, identity.HubspotContactId, cancellationToken);
            var ownPortfolio = false;
            if (profile.CoordinatorActive == true && !string.IsNullOrWhiteSpace(profile.CoordinatorEmail))
            {
                var username = await access.GetUsernameAsync(actorId, cancellationToken);
                var matches = await access.CountMatchingAccountsAsync(profile.CoordinatorEmail, cancellationToken);
                ownPortfolio = CoordinatorPortfolioAuthorization.CanEdit(username, profile.CoordinatorEmail, true, matches);
            }

            return new(profile, ownPortfolio, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return new(null, false, StudentProfileError.Unavailable);
        }
    }
}

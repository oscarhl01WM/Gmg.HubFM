using Hub.Business.Identity;
using Hub.Models.Coverages;
using Hub.Models.Enums;
using Hub.Models.Identity;

namespace Hub.Business.Coverages;

/// <summary>Administra coberturas con identidad y permisos verificados en servidor.</summary>
public sealed class ManageCoverageService(
    IUserAccountRepository accounts,
    ICoverageRepository coverages,
    ICoverageUnitOfWork unitOfWork,
    ISecurityEventSink events,
    IClock clock,
    LocalDateProvider localDate)
{
    public async Task<CoverageResult<CoverageDto>> CreateAsync(Guid actorId, CreateCoverageRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await unitOfWork.ExecuteAsync(async token =>
        {
            var actor = await ActiveActorAsync(actorId, token);
            if (actor is null) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotAuthorized);
            var ownerId = actor.Role == UserRole.Coordination ? actor.Id : request.CoveredAccountId;
            if (actor.Role == UserRole.Coordination && request.CoveredAccountId.HasValue && request.CoveredAccountId != actor.Id)
                return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotAuthorized);
            if (ownerId is null || request.DelegateAccountId is null || request.StartDate is null || request.EndDate is null ||
                ownerId == Guid.Empty || request.DelegateAccountId == Guid.Empty || ownerId == request.DelegateAccountId || request.StartDate > request.EndDate)
                return CoverageResult<CoverageDto>.Failure(CoverageResultCode.Invalid, "Revisa las personas y las fechas de la cobertura.");
            var owner = await accounts.FindByIdAsync(ownerId.Value, token);
            var delegated = await accounts.FindByIdAsync(request.DelegateAccountId.Value, token);
            if (owner?.Role != UserRole.Coordination || delegated?.Role != UserRole.Coordination || delegated.Status != UserAccountStatus.Active)
                return CoverageResult<CoverageDto>.Failure(CoverageResultCode.Conflict, "Las cuentas seleccionadas no cumplen los requisitos.");
            var coverage = new Coverage(owner.Id, delegated.Id, actor.Id, request.StartDate.Value, request.EndDate.Value, clock.UtcNow);
            var securityEvent = Event(actor, SecurityEventAction.CoverageCreated, coverage.Id);
            await coverages.AddAsync(coverage, token);
            await events.WriteAsync(securityEvent, token);
            await coverages.AddChangeAsync(CoverageChange.Create(coverage, actor.Id, securityEvent.Id, clock.UtcNow, CoverageChangeAction.Created), token);
            return CoverageResult<CoverageDto>.Success(await MapAsync(coverage, owner, delegated, actor, true));
        }, cancellationToken);
        if (result.Code == CoverageResultCode.NotAuthorized)
            await RecordDeniedAsync(actorId, SecurityEventAction.CoverageCreated, null, cancellationToken);
        return result;
    }

    public async Task<CoverageResult<CoverageDto>> UpdateDatesAsync(Guid actorId, Guid id, UpdateCoverageDatesRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await unitOfWork.ExecuteAsync(async token =>
        {
            var actor = await ActiveActorAsync(actorId, token);
            if (actor is null) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotAuthorized);
            var coverage = await coverages.FindAsync(id, token);
            if (coverage is null) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotFound);
            if (!CanManage(actor, coverage)) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotAuthorized);
            if (coverage.RevokedAtUtc.HasValue) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.Conflict, "La cobertura ya fue revocada.");
            if (request.StartDate is null || request.EndDate is null || request.StartDate > request.EndDate || !TryVersion(request.Version, out var version))
                return CoverageResult<CoverageDto>.Failure(CoverageResultCode.Invalid, "Revisa las fechas y la versión de la cobertura.");
            if (!coverage.RowVersion.SequenceEqual(version))
                return CoverageResult<CoverageDto>.Failure(CoverageResultCode.Conflict, "La cobertura cambió. Actualiza y revisa antes de guardar.");
            coverages.SetExpectedVersion(coverage, version);
            var previousStart = coverage.StartDate;
            var previousEnd = coverage.EndDate;
            coverage.ChangeDates(request.StartDate.Value, request.EndDate.Value);
            var securityEvent = Event(actor, SecurityEventAction.CoverageDatesChanged, coverage.Id);
            await events.WriteAsync(securityEvent, token);
            await coverages.AddChangeAsync(CoverageChange.Create(coverage, actor.Id, securityEvent.Id, clock.UtcNow,
                CoverageChangeAction.DatesChanged, previousStart, previousEnd), token);
            return await MapResultAsync(coverage, true, token);
        }, cancellationToken);
        if (result.Code == CoverageResultCode.NotAuthorized)
            await RecordDeniedAsync(actorId, SecurityEventAction.CoverageDatesChanged, id, cancellationToken);
        return result;
    }

    public async Task<CoverageResult<CoverageDto>> RevokeAsync(Guid actorId, Guid id, RevokeCoverageRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await unitOfWork.ExecuteAsync(async token =>
        {
            var actor = await ActiveActorAsync(actorId, token);
            if (actor is null) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotAuthorized);
            var coverage = await coverages.FindAsync(id, token);
            if (coverage is null) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotFound);
            if (!CanManage(actor, coverage)) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotAuthorized);
            if (coverage.RevokedAtUtc.HasValue) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.Conflict, "La cobertura ya fue revocada.");
            if (!TryVersion(request.Version, out var version)) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.Invalid, "La versión es obligatoria.");
            coverages.SetExpectedVersion(coverage, version);
            coverage.Revoke(actor.Id, clock.UtcNow);
            var securityEvent = Event(actor, SecurityEventAction.CoverageRevoked, coverage.Id);
            await events.WriteAsync(securityEvent, token);
            await coverages.AddChangeAsync(CoverageChange.Create(coverage, actor.Id, securityEvent.Id, clock.UtcNow,
                CoverageChangeAction.Revoked, coverage.StartDate, coverage.EndDate), token);
            return await MapResultAsync(coverage, true, token);
        }, cancellationToken);
        if (result.Code == CoverageResultCode.NotAuthorized)
            await RecordDeniedAsync(actorId, SecurityEventAction.CoverageRevoked, id, cancellationToken);
        return result;
    }

    public async Task<CoverageResult<CoveragePage<CoverageDto>>> ListAsync(Guid actorId, CoverageView view, int page, int pageSize, CancellationToken token)
    {
        var actor = await ActiveActorAsync(actorId, token);
        if (actor is null || (view == CoverageView.All && actor.Role != UserRole.SuperAdmin) ||
            (view != CoverageView.All && actor.Role != UserRole.Coordination))
        {
            await RecordDeniedAsync(actorId, SecurityEventAction.BusinessReadDenied, null, token);
            return CoverageResult<CoveragePage<CoverageDto>>.Failure(CoverageResultCode.NotAuthorized);
        }
        if (!Enum.IsDefined(view) || page < 1 || pageSize is < 1 or > 100)
            return CoverageResult<CoveragePage<CoverageDto>>.Failure(CoverageResultCode.Invalid);
        var data = await coverages.ListAsync(view, actor.Id, page, pageSize, token);
        var items = new List<CoverageDto>();
        foreach (var coverage in data.Items)
        {
            var mapped = await MapResultAsync(coverage, view != CoverageView.Received, token);
            if (mapped.Value is not null) items.Add(mapped.Value);
        }
        return CoverageResult<CoveragePage<CoverageDto>>.Success(new(items, page, pageSize, data.TotalCount));
    }

    public async Task<CoverageResult<CoverageDto>> GetAsync(Guid actorId, Guid id, CancellationToken token)
    {
        var actor = await ActiveActorAsync(actorId, token);
        if (actor is null)
        {
            await RecordDeniedAsync(actorId, SecurityEventAction.BusinessReadDenied, id, token);
            return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotAuthorized);
        }
        var coverage = await coverages.FindAsync(id, token);
        if (coverage is null || (!CanManage(actor, coverage) && coverage.DelegateAccountId != actor.Id))
        {
            await RecordDeniedAsync(actorId, SecurityEventAction.BusinessReadDenied, id, token);
            return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotFound);
        }
        return await MapResultAsync(coverage, CanManage(actor, coverage), token);
    }

    public async Task<CoverageResult<CoveragePage<CoveragePerson>>> CandidatesAsync(Guid actorId, CandidatePurpose purpose,
        Guid? coveredAccountId, int page, int pageSize, CancellationToken token)
    {
        var actor = await ActiveActorAsync(actorId, token);
        if (actor is null || (purpose == CandidatePurpose.Owner && actor.Role != UserRole.SuperAdmin))
        {
            await RecordDeniedAsync(actorId, SecurityEventAction.BusinessReadDenied, null, token);
            return CoverageResult<CoveragePage<CoveragePerson>>.Failure(CoverageResultCode.NotAuthorized);
        }
        if (!Enum.IsDefined(purpose) || page < 1 || pageSize is < 1 or > 100)
            return CoverageResult<CoveragePage<CoveragePerson>>.Failure(CoverageResultCode.Invalid);
        Guid? ownerId = null;
        if (purpose == CandidatePurpose.Delegate)
        {
            ownerId = actor.Role == UserRole.Coordination ? actor.Id : coveredAccountId;
            if (ownerId is null || (await accounts.FindByIdAsync(ownerId.Value, token))?.Role != UserRole.Coordination)
                return CoverageResult<CoveragePage<CoveragePerson>>.Failure(CoverageResultCode.Invalid);
        }
        return CoverageResult<CoveragePage<CoveragePerson>>.Success(await coverages.CandidatesAsync(purpose, ownerId, page, pageSize, token));
    }

    public async Task<CoverageResult<CoveragePage<CoverageHistoryDto>>> HistoryAsync(Guid actorId, Guid id, int page, int pageSize, CancellationToken token)
    {
        var actor = await ActiveActorAsync(actorId, token);
        if (actor is null) { await RecordDeniedAsync(actorId, SecurityEventAction.BusinessReadDenied, id, token); return CoverageResult<CoveragePage<CoverageHistoryDto>>.Failure(CoverageResultCode.NotAuthorized); }
        var coverage = await coverages.FindAsync(id, token);
        if (coverage is null || !CanManage(actor, coverage)) { await RecordDeniedAsync(actorId, SecurityEventAction.BusinessReadDenied, id, token); return CoverageResult<CoveragePage<CoverageHistoryDto>>.Failure(CoverageResultCode.NotFound); }
        if (page < 1 || pageSize is < 1 or > 100) return CoverageResult<CoveragePage<CoverageHistoryDto>>.Failure(CoverageResultCode.Invalid);
        var history = await coverages.HistoryAsync(id, page, pageSize, token);
        var items = new List<CoverageHistoryDto>();
        foreach (var item in history.Items)
        {
            var person = await accounts.FindByIdAsync(item.ActorAccountId, token);
            if (person is null) continue;
            items.Add(new(item.Id, item.Action.ToString(), item.OccurredAtUtc, Person(person), item.PreviousStartDate,
                item.PreviousEndDate, item.NewStartDate, item.NewEndDate, item.SecurityEventId));
        }
        return CoverageResult<CoveragePage<CoverageHistoryDto>>.Success(new(items, page, pageSize, history.TotalCount));
    }

    private async Task RecordDeniedAsync(Guid actorId, SecurityEventAction action, Guid? targetId, CancellationToken token)
    {
        var actor = await accounts.FindByIdAsync(actorId, token);
        await events.WriteAsync(new SecurityEvent(actor?.Id, action, SecurityEventOutcome.Denied, clock.UtcNow.ToUniversalTime())
        {
            TargetType = targetId.HasValue ? "Coverage" : "CoverageCollection",
            TargetId = targetId?.ToString("D"),
            AuthorizationBasis = AuthorizationBasis.Denied,
            Reason = "NotAuthorized",
        }, token);
    }
    private async Task<UserAccount?> ActiveActorAsync(Guid actorId, CancellationToken token)
    {
        var actor = await accounts.FindByIdAsync(actorId, token);
        return actor is not null && actor.CanSignIn() && !actor.MustChangePassword &&
            actor.Role is UserRole.Coordination or UserRole.SuperAdmin ? actor : null;
    }

    private async Task<CoverageResult<CoverageDto>> MapResultAsync(Coverage coverage, bool includeVersion, CancellationToken token)
    {
        var owner = await accounts.FindByIdAsync(coverage.CoveredAccountId, token);
        var delegated = await accounts.FindByIdAsync(coverage.DelegateAccountId, token);
        var creator = await accounts.FindByIdAsync(coverage.CreatedByAccountId, token);
        if (owner is null || delegated is null || creator is null) return CoverageResult<CoverageDto>.Failure(CoverageResultCode.NotFound);
        return CoverageResult<CoverageDto>.Success(await MapAsync(coverage, owner, delegated, creator, includeVersion));
    }

    private Task<CoverageDto> MapAsync(Coverage coverage, UserAccount owner, UserAccount delegated, UserAccount creator, bool includeVersion)
    {
        var today = localDate.Today();
        var status = coverage.RevokedAtUtc.HasValue ? CoverageTemporalStatus.Revoked :
            today < coverage.StartDate ? CoverageTemporalStatus.Scheduled :
            today > coverage.EndDate ? CoverageTemporalStatus.Expired : CoverageTemporalStatus.Active;
        var suspended = !coverage.RevokedAtUtc.HasValue && (owner.Role != UserRole.Coordination ||
            delegated.Role != UserRole.Coordination || delegated.Status != UserAccountStatus.Active);
        return Task.FromResult(new CoverageDto(coverage.Id, Person(owner), Person(delegated), Person(creator), coverage.StartDate,
            coverage.EndDate, coverage.CreatedAtUtc, status.ToString(), suspended,
            includeVersion ? Convert.ToBase64String(coverage.RowVersion) : null));
    }

    private static bool CanManage(UserAccount actor, Coverage coverage) =>
        actor.Role == UserRole.SuperAdmin || (actor.Role == UserRole.Coordination && coverage.CoveredAccountId == actor.Id);
    private static CoveragePerson Person(UserAccount account) => new(account.Id, account.Email);
    private SecurityEvent Event(UserAccount actor, SecurityEventAction action, Guid id) =>
        new(actor.Id, action, SecurityEventOutcome.Succeeded, clock.UtcNow.ToUniversalTime())
        {
            TargetType = "Coverage", TargetId = id.ToString("D"),
            AuthorizationBasis = actor.Role == UserRole.SuperAdmin ? AuthorizationBasis.SuperAdmin : AuthorizationBasis.OwnPortfolio,
        };
    private static bool TryVersion(string? value, out byte[] version)
    {
        version = [];
        if (string.IsNullOrWhiteSpace(value)) return false;
        try { version = Convert.FromBase64String(value); return version.Length > 0; }
        catch (FormatException) { return false; }
    }
}

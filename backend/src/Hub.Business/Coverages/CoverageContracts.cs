using Hub.Models.Coverages;
using System.Text.Json.Serialization;

namespace Hub.Business.Coverages;

public enum CoverageView { Owned, Received, All }
public enum CandidatePurpose { Delegate, Owner }
public enum CoverageTemporalStatus { Scheduled, Active, Expired, Revoked }
public enum CoverageResultCode { Success, Invalid, NotAuthorized, NotFound, Conflict }

public sealed record CoverageResult<T>(CoverageResultCode Code, T? Value = default, string? Message = null)
{
    public static CoverageResult<T> Success(T value) => new(CoverageResultCode.Success, value);
    public static CoverageResult<T> Failure(CoverageResultCode code, string? message = null) => new(code, default, message);
}

public sealed record CoveragePage<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
public sealed record CoveragePerson(Guid Id, string Label);
public sealed record CoverageDto(Guid Id, CoveragePerson Covered, CoveragePerson Delegate, CoveragePerson CreatedBy,
    DateOnly StartDate, DateOnly EndDate, DateTimeOffset CreatedAtUtc, string TemporalStatus, bool Suspended,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Version);
public sealed record CoverageHistoryDto(Guid Id, string Action, DateTimeOffset OccurredAtUtc, CoveragePerson Actor,
    DateOnly? PreviousStartDate, DateOnly? PreviousEndDate, DateOnly NewStartDate, DateOnly NewEndDate, Guid SecurityEventId);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateCoverageRequest(Guid? CoveredAccountId, Guid? DelegateAccountId, DateOnly? StartDate, DateOnly? EndDate);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateCoverageDatesRequest(DateOnly? StartDate, DateOnly? EndDate, string? Version);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RevokeCoverageRequest(string? Version);

public interface ICoverageRepository
{
    Task<Coverage?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<CoveragePage<Coverage>> ListAsync(CoverageView view, Guid actorId, int page, int pageSize, CancellationToken cancellationToken);
    Task<CoveragePage<CoveragePerson>> CandidatesAsync(CandidatePurpose purpose, Guid? excludedId, int page, int pageSize, CancellationToken cancellationToken);
    Task<CoveragePage<CoverageChange>> HistoryAsync(Guid coverageId, int page, int pageSize, CancellationToken cancellationToken);
    Task AddAsync(Coverage coverage, CancellationToken cancellationToken);
    Task AddChangeAsync(CoverageChange change, CancellationToken cancellationToken);
    void SetExpectedVersion(Coverage coverage, byte[] version);
}

public interface ICoverageUnitOfWork
{
    Task<CoverageResult<T>> ExecuteAsync<T>(Func<CancellationToken, Task<CoverageResult<T>>> operation, CancellationToken cancellationToken);
}

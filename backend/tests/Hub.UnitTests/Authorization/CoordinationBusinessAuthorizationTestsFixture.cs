using Hub.Business.Authorization;
using Hub.Business.Identity;
using Hub.Models.Enums;
using Hub.Models.Identity;

namespace Hub.UnitTests.Authorization;

internal sealed class CoordinationBusinessAuthorizationTestsFixture : IUserAccountRepository,
    ICoverageAuthorizationReader, ISecurityEventSink, IClock
{
    private readonly Dictionary<Guid, UserAccount> _accounts = [];

    public List<SecurityEvent> Events { get; } = [];
    public HashSet<DateOnly> CoveredDates { get; } = [];
    public DateTimeOffset UtcNow => new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    public BusinessAuthorizationService Service { get; }

    public CoordinationBusinessAuthorizationTestsFixture() => Service = new(this, this, this, this);

    public UserAccount AddAccount(UserRole role, UserAccountStatus status = UserAccountStatus.Active,
        bool canEditAcrossPortfolios = false)
    {
        var account = new UserAccount
        {
            Id = Guid.NewGuid(),
            Email = $"{Guid.NewGuid():N}@example.test",
            Role = role,
            Status = status,
            PasswordHash = "synthetic-hash",
            CanEditAcrossPortfolios = canEditAcrossPortfolios,
            CreatedAtUtc = UtcNow,
        };
        _accounts.Add(account.Id, account);
        return account;
    }

    public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_accounts.GetValueOrDefault(id));

    public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(Guid delegateAccountId, Guid portfolioOwnerAccountId,
        DateOnly localDate, CancellationToken cancellationToken) =>
        Task.FromResult<CoverageAuthorizationMatch?>(CoveredDates.Contains(localDate) ? new(Guid.Parse("00000000-0000-0000-0000-000000000001"), portfolioOwnerAccountId, UtcNow) : null);

    public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
    {
        securityEvent.Validate();
        Events.Add(securityEvent);
        return Task.CompletedTask;
    }
}

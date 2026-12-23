using Hub.Business.Authorization;
using Hub.Business.Identity;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Authorization;

public sealed class CoordinationBusinessAuthorizationTests
{
    [Fact]
    public async Task ActiveCoordinatorCanReadAnyBusinessWithoutCreatingAnEvent()
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);

        var decision = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Read,
            Guid.NewGuid(), BusinessLifecycleState.Graduated);

        Assert.Equal(new AuthorizationDecision(true, AuthorizationBasis.CoordinationRead, AuthorizationReasonCode.Allowed), decision);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public async Task ActiveCoordinatorCanEditOwnActivePortfolioByLocalAccountId()
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);

        var decision = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, coordinator.Id, new DateOnly(2026, 12, 22));

        Assert.Equal(new AuthorizationDecision(true, AuthorizationBasis.OwnPortfolio, AuthorizationReasonCode.Allowed), decision);
        Assert.Equal(AuthorizationBasis.OwnPortfolio, Assert.Single(fixture.Events).AuthorizationBasis);
        Assert.Equal("Business", fixture.Events[0].TargetType);
    }

    [Theory]
    [InlineData(2026, 12, 22)]
    [InlineData(2026, 12, 28)]
    public async Task CoverageReaderReceivesInclusiveLocalDate(int year, int month, int day)
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.Coordination);
        fixture.CoveredDates.Add(new DateOnly(year, month, day));
        fixture.UtcNow = new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero);

        var decision = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner.Id, new DateOnly(year, month, day));

        Assert.True(decision.Allowed);
        Assert.Equal(AuthorizationBasis.ActiveCoverage, decision.AuthorizationBasis);
        Assert.Equal(new DateOnly(year, month, day), fixture.LastCoverageDate);
    }

    [Fact]
    public async Task ActiveCoverageCanAuthorizeWhenPortfolioOwnerAccountIsInactive()
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.Coordination, UserAccountStatus.Deactivated);
        fixture.CoveredDates.Add(new DateOnly(2026, 12, 22));

        var decision = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner.Id, new DateOnly(2026, 12, 22));

        Assert.True(decision.Allowed);
        Assert.Equal(AuthorizationBasis.ActiveCoverage, decision.AuthorizationBasis);
    }

    [Fact]
    public async Task CoverageDoesNotAuthorizePortfolioOwnedByNonCoordinator()
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.SuperAdmin);
        var localDate = new DateOnly(2026, 12, 22);
        fixture.CoveredDates.Add(localDate);

        var decision = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner.Id, localDate);

        Assert.False(decision.Allowed);
        Assert.Equal(AuthorizationReasonCode.NoApplicablePermission, decision.ReasonCode);
        Assert.Equal(0, fixture.CoverageChecks);
    }

    [Fact]
    public async Task UnresolvedOwnerDoesNotGrantOwnOrCoveragePermission()
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        fixture.CoveredDates.Add(new DateOnly(2026, 12, 22));

        var decision = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, Guid.NewGuid(), new DateOnly(2026, 12, 22));

        Assert.False(decision.Allowed);
        Assert.Equal(AuthorizationReasonCode.OwnerNotResolved, decision.ReasonCode);
        Assert.Equal(0, fixture.CoverageChecks);
    }

    [Fact]
    public async Task HistoricalBusinessIsDeniedForEveryRoleAndAudited()
    {
        var fixture = new Fixture();
        var admin = fixture.AddAccount(UserRole.SuperAdmin);

        var decision = await fixture.AuthorizeAsync(admin.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Graduated);

        Assert.False(decision.Allowed);
        Assert.Equal(AuthorizationReasonCode.HistoricalBusiness, decision.ReasonCode);
        Assert.Equal(SecurityEventAction.BusinessMutationDecision, Assert.Single(fixture.Events).Action);
    }

    [Fact]
    public async Task DeniedReadIsRecordedButAllowedReadIsNot()
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        var businessId = Guid.NewGuid();

        var allowed = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Read,
            businessId, BusinessLifecycleState.Active);
        Assert.True(allowed.Allowed);
        Assert.Empty(fixture.Events);

        var denied = await fixture.AuthorizeAsync(Guid.NewGuid(), ProtectedBusinessAction.Read,
            businessId, BusinessLifecycleState.Active);
        Assert.False(denied.Allowed);
        var securityEvent = Assert.Single(fixture.Events);
        Assert.Equal(SecurityEventAction.BusinessReadDenied, securityEvent.Action);
        Assert.Equal(businessId.ToString("D"), securityEvent.TargetId);
        Assert.Equal(AuthorizationBasis.Denied, securityEvent.AuthorizationBasis);
    }

    [Fact]
    public async Task MutatingDecisionIsAuditedBeforeReturning()
    {
        var fixture = new Fixture();
        var coordinator = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.Coordination);
        var businessId = Guid.NewGuid();

        var decision = await fixture.AuthorizeAsync(coordinator.Id, ProtectedBusinessAction.Mutate,
            businessId, BusinessLifecycleState.Active, owner.Id);

        Assert.False(decision.Allowed);
        var securityEvent = Assert.Single(fixture.Events);
        Assert.Equal(SecurityEventAction.BusinessMutationDecision, securityEvent.Action);
        Assert.Equal(businessId.ToString("D"), securityEvent.TargetId);
    }

    [Fact]
    public async Task CoverageDecisionRecordsCoverageAndUsesServerDate()
    {
        var fixture = new Fixture();
        var actor = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.Coordination);
        fixture.CoveredDates.Add(new DateOnly(2026, 12, 22));
        var decision = await fixture.AuthorizeAsync(actor.Id, ProtectedBusinessAction.Mutate, Guid.NewGuid(),
            BusinessLifecycleState.Active, owner.Id, new DateOnly(1900, 1, 1));
        Assert.Equal(AuthorizationBasis.ActiveCoverage, decision.AuthorizationBasis);
        Assert.NotNull(decision.CoverageId);
        Assert.Equal(decision.CoverageId, Assert.Single(fixture.Events).CoverageId);
        Assert.Equal(new DateOnly(2026, 12, 22), fixture.LastCoverageDate);
    }

    [Fact]
    public async Task ZoneFailureDoesNotPreventOwnPortfolioButDeniesCoverage()
    {
        var fixture = new Fixture();
        var actor = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.Coordination);
        var service = new BusinessAuthorizationService(fixture, fixture, fixture, fixture,
            new Hub.Business.Coverages.LocalDateProvider(fixture, _ => throw new TimeZoneNotFoundException()));
        var own = await service.AuthorizeAsync(new(actor.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, actor.Id, null), default);
        var covered = await service.AuthorizeAsync(new(actor.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner.Id, null), default);
        Assert.Equal(AuthorizationBasis.OwnPortfolio, own.AuthorizationBasis);
        Assert.False(covered.Allowed);
        Assert.Equal(AuthorizationReasonCode.MissingLocalDate, covered.ReasonCode);
    }
    [Fact]
    public async Task CoverageReadFailureNeverGrantsAccess()
    {
        var fixture = new Fixture { FailCoverageRead = true };
        var actor = fixture.AddAccount(UserRole.Coordination);
        var owner = fixture.AddAccount(UserRole.Coordination);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.AuthorizeAsync(actor.Id, ProtectedBusinessAction.Mutate,
            Guid.NewGuid(), BusinessLifecycleState.Active, owner.Id, null));
        Assert.Empty(fixture.Events);
    }
    private sealed class Fixture : IUserAccountRepository, ICoverageAuthorizationReader, ISecurityEventSink, IClock
    {
        private readonly Dictionary<Guid, UserAccount> _accounts = [];
        public List<SecurityEvent> Events { get; } = [];
        public HashSet<DateOnly> CoveredDates { get; } = [];
        public int CoverageChecks { get; private set; }
        public bool FailCoverageRead { get; set; }
        public DateOnly? LastCoverageDate { get; private set; }
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        public BusinessAuthorizationService Service { get; }

        public Fixture() => Service = new(this, this, this, this);

        public UserAccount AddAccount(UserRole role, UserAccountStatus status = UserAccountStatus.Active)
        {
            var account = new UserAccount
            {
                Id = Guid.NewGuid(),
                Email = $"{Guid.NewGuid():N}@example.test",
                Role = role,
                Status = status,
                PasswordHash = "synthetic-hash",
                CreatedAtUtc = UtcNow,
            };
            _accounts.Add(account.Id, account);
            return account;
        }

        public Task<AuthorizationDecision> AuthorizeAsync(Guid actorId, ProtectedBusinessAction action,
            Guid? businessId, BusinessLifecycleState state, Guid? ownerId = null, DateOnly? localDate = null) =>
            Service.AuthorizeAsync(new(actorId, action, businessId, state, ownerId, localDate), default);

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_accounts.GetValueOrDefault(id));

        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(Guid delegateAccountId, Guid portfolioOwnerAccountId,
            DateOnly localDate, CancellationToken cancellationToken)
        {
            if (FailCoverageRead) throw new InvalidOperationException("coverage unavailable");
            CoverageChecks++;
            LastCoverageDate = localDate;
            return Task.FromResult<CoverageAuthorizationMatch?>(CoveredDates.Contains(localDate) ? new(Guid.Parse("00000000-0000-0000-0000-000000000001"), portfolioOwnerAccountId, UtcNow) : null);
        }

        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
        {
            securityEvent.Validate();
            Events.Add(securityEvent);
            return Task.CompletedTask;
        }
    }
}

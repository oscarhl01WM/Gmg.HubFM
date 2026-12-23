using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class SetCrossPortfolioEditTests
{
    [Fact]
    public async Task ActiveSuperAdminCanGrantAndRevokePermissionWithAudit()
    {
        var fixture = new Fixture();

        Assert.Equal(IdentityResult.Success, await fixture.Service.SetAsync(fixture.Admin.Id, fixture.Target.Id, true, default));
        Assert.True(fixture.Target.CanEditAcrossPortfolios);
        var grant = Assert.Single(fixture.Events);
        Assert.Equal(SecurityEventAction.CrossPortfolioPermissionChanged, grant.Action);
        Assert.Equal(AuthorizationBasis.SuperAdmin, grant.AuthorizationBasis);
        Assert.Equal(fixture.Target.Id.ToString("D"), grant.TargetId);

        fixture.Events.Clear();
        Assert.Equal(IdentityResult.Success, await fixture.Service.SetAsync(fixture.Admin.Id, fixture.Target.Id, false, default));
        Assert.False(fixture.Target.CanEditAcrossPortfolios);
        Assert.Equal("Revoked", Assert.Single(fixture.Events).Reason);
    }

    [Fact]
    public async Task NoOpDoesNotCreateDuplicatePermissionEvent()
    {
        var fixture = new Fixture();

        Assert.Equal(IdentityResult.Success, await fixture.Service.SetAsync(fixture.Admin.Id, fixture.Target.Id, false, default));

        Assert.Empty(fixture.Events);
    }

    [Fact]
    public async Task CoordinatorCannotChangePermission()
    {
        var fixture = new Fixture();

        var result = await fixture.Service.SetAsync(fixture.Target.Id, fixture.Target.Id, true, default);

        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.False(fixture.Target.CanEditAcrossPortfolios);
        Assert.Equal(SecurityEventOutcome.Denied, Assert.Single(fixture.Events).Outcome);
    }

    [Theory]
    [InlineData(UserAccountStatus.Deactivated, UserRole.Coordination)]
    [InlineData(UserAccountStatus.Active, UserRole.SuperAdmin)]
    public async Task InactiveOrNonCoordinationTargetIsRejected(UserAccountStatus status, UserRole role)
    {
        var fixture = new Fixture();
        fixture.Target.Status = status;
        fixture.Target.Role = role;

        var result = await fixture.Service.SetAsync(fixture.Admin.Id, fixture.Target.Id, true, default);

        Assert.Equal(IdentityResult.IneligibleTarget, result);
        Assert.False(fixture.Target.CanEditAcrossPortfolios);
        Assert.Equal(SecurityEventOutcome.Failed, Assert.Single(fixture.Events).Outcome);
    }

    [Fact]
    public async Task AuditFailurePreventsUnitOfWorkCommit()
    {
        var fixture = new Fixture { FailAudit = true };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            fixture.Service.SetAsync(fixture.Admin.Id, fixture.Target.Id, true, default));

        Assert.False(fixture.UnitOfWorkCommitted);
    }

    [Fact]
    public async Task ConcurrentUnitOfWorkResultDoesNotChangePermission()
    {
        var fixture = new Fixture { ConcurrentChange = true };

        var result = await fixture.Service.SetAsync(fixture.Admin.Id, fixture.Target.Id, true, default);

        Assert.Equal(IdentityResult.ConcurrentChange, result);
        Assert.False(fixture.Target.CanEditAcrossPortfolios);
    }

    private sealed class Fixture : IUserAccountRepository, IIdentityUnitOfWork, ISecurityEventSink, IClock
    {
        public UserAccount Admin { get; } = NewAccount(UserRole.SuperAdmin);
        public UserAccount Target { get; } = NewAccount(UserRole.Coordination);
        public List<SecurityEvent> Events { get; } = [];
        public bool FailAudit { get; init; }
        public bool ConcurrentChange { get; init; }
        public bool UnitOfWorkCommitted { get; private set; }
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public SetCrossPortfolioEditService Service { get; }

        public Fixture() => Service = new(this, this, this, this);

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(id == Admin.Id ? Admin : id == Target.Id ? Target : null);

        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => Task.CompletedTask;

        public async Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation,
            CancellationToken cancellationToken)
        {
            if (ConcurrentChange) return IdentityResult.ConcurrentChange;
            try
            {
                var result = await operation(cancellationToken);
                UnitOfWorkCommitted = result == IdentityResult.Success;
                return result;
            }
            catch
            {
                UnitOfWorkCommitted = false;
                throw;
            }
        }

        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
        {
            if (FailAudit) throw new InvalidOperationException("audit failed");
            securityEvent.Validate();
            Events.Add(securityEvent);
            return Task.CompletedTask;
        }

        private static UserAccount NewAccount(UserRole role) => new()
        {
            Id = Guid.NewGuid(),
            Email = $"{Guid.NewGuid():N}@example.test",
            Role = role,
            Status = UserAccountStatus.Active,
            PasswordHash = "synthetic-hash",
            CreatedAtUtc = DateTimeOffset.UnixEpoch,
        };
    }
}

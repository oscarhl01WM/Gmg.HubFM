using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class DeactivateUserTests
{
    [Fact]
    public async Task Deactivate_CoordinatorIsNotAuthorized()
    {
        var actor = CreateAccount(UserRole.Coordination);
        var target = CreateAccount(UserRole.Coordination);
        var fixture = new DeactivationFixture(actor, target);

        var result = await fixture.Service.DeactivateAsync(actor.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Equal(UserAccountStatus.Active, target.Status);
        Assert.Empty(fixture.RevokedSessions);
        Assert.Empty(fixture.InvalidatedLinks);
        Assert.Equal(SecurityEventOutcome.Denied, Assert.Single(fixture.Events).Outcome);
    }

    [Fact]
    public async Task Deactivate_LastActiveSuperAdmin_IsRejected()
    {
        var admin = CreateAccount(UserRole.SuperAdmin);
        var fixture = new DeactivationFixture(admin);

        var result = await fixture.Service.DeactivateAsync(admin.Id, admin.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.LastActiveSuperAdmin, result);
        Assert.Equal(UserAccountStatus.Active, admin.Status);
        Assert.Empty(fixture.RevokedSessions);
        Assert.Empty(fixture.InvalidatedLinks);
    }

    [Fact]
    public async Task Deactivate_Authorized_RevokesSessionsAndLinks()
    {
        var admin = CreateAccount(UserRole.SuperAdmin);
        var target = CreateAccount(UserRole.Coordination);
        var fixture = new DeactivationFixture(admin, target);

        var result = await fixture.Service.DeactivateAsync(admin.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.Success, result);
        Assert.Equal(UserAccountStatus.Deactivated, target.Status);
        Assert.Equal(target.Id, Assert.Single(fixture.RevokedSessions));
        Assert.Equal(target.Id, Assert.Single(fixture.InvalidatedLinks));
        Assert.Equal(SecurityEventOutcome.Succeeded, Assert.Single(fixture.Events).Outcome);
    }

    [Fact]
    public async Task Deactivate_ConcurrentAdminRequests_LeavesAnActiveSuperAdmin()
    {
        var first = CreateAccount(UserRole.SuperAdmin);
        var second = CreateAccount(UserRole.SuperAdmin);
        var fixture = new DeactivationFixture(first, second);

        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstRequest = Task.Run(async () =>
        {
            await start.Task;
            return await fixture.Service.DeactivateAsync(first.Id, second.Id, CancellationToken.None);
        });
        var secondRequest = Task.Run(async () =>
        {
            await start.Task;
            return await fixture.Service.DeactivateAsync(second.Id, first.Id, CancellationToken.None);
        });
        start.SetResult();
        var results = await Task.WhenAll(firstRequest, secondRequest);

        Assert.Single(results, result => result == IdentityResult.Success);
        Assert.Single(fixture.Accounts, account =>
            account.Role == UserRole.SuperAdmin && account.Status == UserAccountStatus.Active);
    }

    private static UserAccount CreateAccount(UserRole role) =>
        new()
        {
            Id = Guid.NewGuid(),
            Email = "synthetic@example.test",
            Role = role,
            Status = UserAccountStatus.Active,
            PasswordHash = "protected-credential",
            CreatedAtUtc = DateTimeOffset.UnixEpoch,
            CreatedByUserId = Guid.NewGuid(),
        };

    private sealed class DeactivationFixture :
        IUserAccountRepository,
        IIdentityUnitOfWork,
        ISessionRevoker,
        IPasswordLinkService,
        IClock,
        ISecurityEventSink
    {
        private readonly SemaphoreSlim gate = new(1, 1);

        public DeactivationFixture(params UserAccount[] accounts)
        {
            Accounts = [.. accounts];
            Service = new DeactivateUserService(this, this, this, this, this, this);
        }

        public List<UserAccount> Accounts { get; }

        public List<Guid> RevokedSessions { get; } = [];

        public List<Guid> InvalidatedLinks { get; } = [];

        public List<SecurityEvent> Events { get; } = [];

        public DeactivateUserService Service { get; }

        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Accounts.Find(account => account.Id == id));

        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(Accounts.Find(account =>
                string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UserAccount>>(Accounts);

        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Accounts.Count(account =>
                account.Role == UserRole.SuperAdmin && account.Status == UserAccountStatus.Active));

        public Task AddAsync(UserAccount account, CancellationToken cancellationToken)
        {
            Accounts.Add(account);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public async Task<IdentityResult> ExecuteAtomicallyAsync(
            Func<CancellationToken, Task<IdentityResult>> operation,
            CancellationToken cancellationToken)
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                return await operation(cancellationToken);
            }
            finally
            {
                gate.Release();
            }
        }

        public Task RevokeAllAsync(Guid accountId, CancellationToken cancellationToken)
        {
            RevokedSessions.Add(accountId);
            return Task.CompletedTask;
        }

        public Task InvalidateAsync(Guid accountId, CancellationToken cancellationToken)
        {
            InvalidatedLinks.Add(accountId);
            return Task.CompletedTask;
        }

        public Task<IssuedPasswordLink> IssueAsync(
            Guid accountId,
            PasswordLinkPurpose purpose,
            TimeSpan lifetime,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> TryConsumeAsync(Guid accountId, string token, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
        {
            lock (Events)
            {
                Events.Add(securityEvent);
            }
            return Task.CompletedTask;
        }
    }
}

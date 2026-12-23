using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class ReactivateUserTests
{
    [Fact]
    public async Task Reactivate_EmailUsedByActiveAccount_IsRejectedIgnoringCase()
    {
        var admin = CreateAccount(UserRole.SuperAdmin, UserAccountStatus.Active);
        var target = CreateAccount(UserRole.Coordination, UserAccountStatus.Deactivated);
        var other = CreateAccount(UserRole.Coordination, UserAccountStatus.Active);
        target.Email = "person@example.test";
        other.Email = "PERSON@example.test";
        var fixture = new ReactivationFixture(admin, target, other);

        var result = await fixture.Service.ReactivateAsync(admin.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.DuplicateEmail, result);
        Assert.Equal(UserAccountStatus.Deactivated, target.Status);
        Assert.Empty(fixture.IssuedFor);
    }

    [Fact]
    public async Task Reactivate_Admin_RequiresNewPasswordAndSendsLink()
    {
        var admin = CreateAccount(UserRole.SuperAdmin, UserAccountStatus.Active);
        var target = CreateAccount(UserRole.Coordination, UserAccountStatus.Deactivated);
        target.CanEditAcrossPortfolios = true;
        var fixture = new ReactivationFixture(admin, target);

        var result = await fixture.Service.ReactivateAsync(admin.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.Success, result);
        Assert.Equal(UserAccountStatus.PendingReactivation, target.Status);
        Assert.False(target.CanEditAcrossPortfolios);
        Assert.False(target.CanSignIn());
        Assert.Equal(target.Id, Assert.Single(fixture.IssuedFor));
        Assert.Equal(target.Email, Assert.Single(fixture.Recipients));
        Assert.Contains(fixture.Events, item => item.Action == SecurityEventAction.AccountReactivationRequested && item.Outcome == SecurityEventOutcome.Succeeded);
    }

    [Fact]
    public async Task Reactivate_Coordinator_IsDeniedWithoutSending()
    {
        var actor = CreateAccount(UserRole.Coordination, UserAccountStatus.Active);
        var target = CreateAccount(UserRole.Coordination, UserAccountStatus.Deactivated);
        var fixture = new ReactivationFixture(actor, target);

        var result = await fixture.Service.ReactivateAsync(actor.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Equal(UserAccountStatus.Deactivated, target.Status);
        Assert.Empty(fixture.IssuedFor);
        Assert.Empty(fixture.Recipients);
    }

    [Theory]
    [InlineData(EmailDeliveryOutcome.Failed)]
    [InlineData(EmailDeliveryOutcome.NotConfigured)]
    [InlineData(EmailDeliveryOutcome.Unspecified)]
    public async Task Reactivate_DeliveryFails_StaysPendingAndReportsFailure(
        EmailDeliveryOutcome outcome)
    {
        var admin = CreateAccount(UserRole.SuperAdmin, UserAccountStatus.Active);
        var target = CreateAccount(UserRole.Coordination, UserAccountStatus.Deactivated);
        var fixture = new ReactivationFixture(admin, target) { DeliveryOutcome = outcome };

        var result = await fixture.Service.ReactivateAsync(admin.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.DeliveryFailed, result);
        Assert.Equal(UserAccountStatus.PendingReactivation, target.Status);
        Assert.False(target.CanSignIn());
        Assert.Contains(fixture.Events, item => item.Action == SecurityEventAction.AccountReactivationRequested && item.Outcome == SecurityEventOutcome.Succeeded);
        Assert.Contains(fixture.Events, item => item.Action == SecurityEventAction.PasswordLinkDelivery && item.Outcome == SecurityEventOutcome.Failed);
    }

    [Fact]
    public async Task Reactivate_AlreadyActive_IsRejected()
    {
        var admin = CreateAccount(UserRole.SuperAdmin, UserAccountStatus.Active);
        var target = CreateAccount(UserRole.Coordination, UserAccountStatus.Active);
        var fixture = new ReactivationFixture(admin, target);

        var result = await fixture.Service.ReactivateAsync(admin.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Empty(fixture.IssuedFor);
        Assert.Empty(fixture.Recipients);
    }

    [Fact]
    public async Task Reactivate_InvalidLinkLifetime_DoesNotChangeAccount()
    {
        var admin = CreateAccount(UserRole.SuperAdmin, UserAccountStatus.Active);
        var target = CreateAccount(UserRole.Coordination, UserAccountStatus.Deactivated);
        var fixture = new ReactivationFixture(admin, target) { Lifetime = TimeSpan.Zero };

        var result = await fixture.Service.ReactivateAsync(admin.Id, target.Id, CancellationToken.None);

        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Equal(UserAccountStatus.Deactivated, target.Status);
        Assert.Empty(fixture.IssuedFor);
    }

    private static UserAccount CreateAccount(UserRole role, UserAccountStatus status) =>
        new()
        {
            Id = Guid.NewGuid(),
            Email = $"{Guid.NewGuid()}@example.test",
            Role = role,
            Status = status,
            PasswordHash = "protected-credential",
            CreatedAtUtc = DateTimeOffset.UnixEpoch,
            CreatedByUserId = Guid.NewGuid(),
        };

    private sealed class ReactivationFixture :
        IUserAccountRepository,
        IIdentityUnitOfWork,
        IPasswordLinkService,
        IPasswordLinkSettings,
        IPasswordLinkUrlFactory,
        IEmailSender,
        IClock,
        ISecurityEventSink
    {
        private readonly List<UserAccount> accounts;

        public ReactivationFixture(params UserAccount[] accounts)
        {
            this.accounts = [.. accounts];
            Service = new ReactivateUserService(this, this, this, this, this, this, this, this);
        }

        public ReactivateUserService Service { get; }

        public List<Guid> IssuedFor { get; } = [];

        public List<string> Recipients { get; } = [];

        public List<SecurityEvent> Events { get; } = [];

        public EmailDeliveryOutcome DeliveryOutcome { get; init; } = EmailDeliveryOutcome.AcceptedByService;

        public TimeSpan Lifetime { get; init; } = TimeSpan.FromHours(24);

        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(accounts.Find(account => account.Id == id));

        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult(accounts.Find(account => account.Status != UserAccountStatus.Deactivated && string.Equals(account.Email, email, StringComparison.OrdinalIgnoreCase)));

        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<UserAccount>>(accounts);

        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(accounts.Count(account =>
                account.Role == UserRole.SuperAdmin && account.Status == UserAccountStatus.Active));

        public Task AddAsync(UserAccount account, CancellationToken cancellationToken)
        {
            accounts.Add(account);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IdentityResult> ExecuteAtomicallyAsync(
            Func<CancellationToken, Task<IdentityResult>> operation,
            CancellationToken cancellationToken) => operation(cancellationToken);

        public Task<IssuedPasswordLink> IssueAsync(
            Guid accountId,
            PasswordLinkPurpose purpose,
            TimeSpan lifetime,
            CancellationToken cancellationToken)
        {
            Assert.Equal(PasswordLinkPurpose.Reactivation, purpose);
            IssuedFor.Add(accountId);
            return Task.FromResult(new IssuedPasswordLink
            {
                Token = "synthetic-token",
                ExpiresAtUtc = UtcNow.Add(lifetime),
            });
        }

        public Task<bool> TryConsumeAsync(Guid accountId, string token, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task InvalidateAsync(Guid accountId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<TimeSpan> GetLifetimeAsync(CancellationToken cancellationToken) => Task.FromResult(Lifetime);

        public Uri Create(Guid accountId, string token) =>
            new("https://example.test/reset-password");

        public Task<EmailDeliveryOutcome> SendPasswordLinkAsync(
            string recipient,
            Uri passwordLink,
            CancellationToken cancellationToken)
        {
            Recipients.Add(recipient);
            return Task.FromResult(DeliveryOutcome);
        }

        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
        {
            Events.Add(securityEvent);
            return Task.CompletedTask;
        }
    }
}

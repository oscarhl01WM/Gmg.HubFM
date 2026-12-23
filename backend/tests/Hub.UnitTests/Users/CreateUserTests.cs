using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class CreateUserTests
{
    [Theory]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.Coordination)]
    public async Task Create_Admin_CreatesPendingAccountAndSendsLink(UserRole role)
    {
        var admin = CreateActor(UserRole.SuperAdmin);
        var fixture = new CreationFixture(admin);

        var result = await fixture.Service.CreateAsync(
            admin.Id, "person@example.test", role, CancellationToken.None);

        Assert.Equal(IdentityResult.Success, result);
        var account = Assert.Single(fixture.Accounts, item => item.Id != admin.Id);
        Assert.Equal(UserAccountStatus.PendingInitialPassword, account.Status);
        Assert.Equal(role, account.Role);
        Assert.Equal(admin.Id, account.CreatedByUserId);
        Assert.Null(account.PasswordHash);
        Assert.False(account.CanSignIn());
        Assert.Equal(account.Id, Assert.Single(fixture.IssuedFor));
        Assert.Equal(account.Email, Assert.Single(fixture.Recipients));
        Assert.Contains(fixture.Events, item => item.Action == SecurityEventAction.AccountCreated && item.Outcome == SecurityEventOutcome.Succeeded);
    }

    [Fact]
    public async Task Create_Coordinator_IsDenied()
    {
        var coordinator = CreateActor(UserRole.Coordination);
        var fixture = new CreationFixture(coordinator);

        var result = await fixture.Service.CreateAsync(
            coordinator.Id, "person@example.test", UserRole.Coordination, CancellationToken.None);

        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Single(fixture.Accounts);
        Assert.Empty(fixture.IssuedFor);
        Assert.Empty(fixture.Recipients);
    }

    [Fact]
    public async Task Create_DuplicateIgnoringCase_IsRejected()
    {
        var admin = CreateActor(UserRole.SuperAdmin);
        admin.Email = "Person@example.test";
        var fixture = new CreationFixture(admin);

        var result = await fixture.Service.CreateAsync(
            admin.Id, "person@EXAMPLE.test", UserRole.Coordination, CancellationToken.None);

        Assert.Equal(IdentityResult.DuplicateEmail, result);
        Assert.Single(fixture.Accounts);
        Assert.Empty(fixture.Recipients);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("Name <person@example.test>")]
    [InlineData(" person@example.test")]
    public async Task Create_InvalidEmail_IsRejected(string email)
    {
        var admin = CreateActor(UserRole.SuperAdmin);
        var fixture = new CreationFixture(admin);

        var result = await fixture.Service.CreateAsync(admin.Id, email, UserRole.Coordination, CancellationToken.None);

        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Single(fixture.Accounts);
    }

    [Fact]
    public async Task Create_InvalidRole_IsRejected()
    {
        var admin = CreateActor(UserRole.SuperAdmin);
        var fixture = new CreationFixture(admin);

        var result = await fixture.Service.CreateAsync(
            admin.Id, "person@example.test", (UserRole)99, CancellationToken.None);

        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Single(fixture.Accounts);
    }

    [Fact]
    public async Task Create_DeliveryFailure_KeepsAccountPending()
    {
        var admin = CreateActor(UserRole.SuperAdmin);
        var fixture = new CreationFixture(admin) { DeliveryOutcome = EmailDeliveryOutcome.Failed };

        var result = await fixture.Service.CreateAsync(
            admin.Id, "person@example.test", UserRole.Coordination, CancellationToken.None);

        Assert.Equal(IdentityResult.DeliveryFailed, result);
        var account = Assert.Single(fixture.Accounts, item => item.Id != admin.Id);
        Assert.Equal(UserAccountStatus.PendingInitialPassword, account.Status);
        Assert.False(account.CanSignIn());
        Assert.Contains(fixture.Events, item => item.Action == SecurityEventAction.AccountCreated && item.Outcome == SecurityEventOutcome.Succeeded);
        Assert.Contains(fixture.Events, item => item.Action == SecurityEventAction.PasswordLinkDelivery && item.Outcome == SecurityEventOutcome.Failed);
    }

    [Fact]
    public async Task Create_InsecureLink_IsNotSent()
    {
        var admin = CreateActor(UserRole.SuperAdmin);
        var fixture = new CreationFixture(admin) { LinkUrl = new Uri("http://example.test/reset-password") };

        var result = await fixture.Service.CreateAsync(admin.Id, "person@example.test", UserRole.Coordination, CancellationToken.None);

        Assert.Equal(IdentityResult.DeliveryFailed, result);
        Assert.Empty(fixture.Recipients);
    }

    private static UserAccount CreateActor(UserRole role) =>
        new()
        {
            Id = Guid.NewGuid(),
            Email = "admin@example.test",
            Role = role,
            Status = UserAccountStatus.Active,
            PasswordHash = "protected-credential",
            CreatedAtUtc = DateTimeOffset.UnixEpoch,
            CreatedByUserId = Guid.NewGuid(),
        };

    private sealed class CreationFixture :
        IUserAccountRepository,
        IIdentityUnitOfWork,
        IPasswordLinkService,
        IPasswordLinkSettings,
        IPasswordLinkUrlFactory,
        IEmailSender,
        IClock,
        ISecurityEventSink
    {
        public CreationFixture(params UserAccount[] accounts)
        {
            Accounts = [.. accounts];
            Service = new CreateUserService(this, this, this, this, this, this, this, this);
        }

        public CreateUserService Service { get; }

        public List<UserAccount> Accounts { get; }

        public List<Guid> IssuedFor { get; } = [];

        public List<string> Recipients { get; } = [];

        public List<SecurityEvent> Events { get; } = [];

        public EmailDeliveryOutcome DeliveryOutcome { get; init; } = EmailDeliveryOutcome.AcceptedByService;

        public Uri LinkUrl { get; init; } = new("https://example.test/reset-password");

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
            Assert.Equal(PasswordLinkPurpose.InitialPassword, purpose);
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

        public Task<TimeSpan> GetLifetimeAsync(CancellationToken cancellationToken) =>
            Task.FromResult(TimeSpan.FromHours(24));

        public Uri Create(Guid accountId, string token) => LinkUrl;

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

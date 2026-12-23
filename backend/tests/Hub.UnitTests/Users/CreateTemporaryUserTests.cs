using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class CreateTemporaryUserTests
{
    [Fact]
    public async Task Create_RequiresChangeAndStoresOnlyHash()
    {
        var f = new Fixture();
        var result = await f.Service.CreateAsync(f.Admin.Id, "person@example.test", UserRole.Coordination, "Valid temporary 123", default);

        Assert.Equal(IdentityResult.Success, result);
        var account = Assert.Single(f.Accounts, x => x.Id != f.Admin.Id);
        Assert.True(account.MustChangePassword);
        Assert.True(account.CanSignIn());
        Assert.Equal("synthetic-hash", account.PasswordHash);
        Assert.DoesNotContain("Valid temporary 123", account.PasswordHash);
    }

    [Fact]
    public async Task Create_SameEmailAsDeactivatedAccount_IsAllowed()
    {
        var f = new Fixture();
        f.Accounts.Add(new UserAccount { Id = Guid.NewGuid(), Email = "PERSON@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Deactivated, CreatedAtUtc = f.UtcNow });
        var result = await f.Service.CreateAsync(f.Admin.Id, "person@example.test", UserRole.Coordination, "Valid temporary 123", default);
        Assert.Equal(IdentityResult.Success, result);
    }

    [Fact]
    public async Task Create_EmailAlreadyUsedByActiveOrPending_IsRejectedIgnoringCase()
    {
        var f = new Fixture();
        var result = await f.Service.CreateAsync(f.Admin.Id, "ADMIN@EXAMPLE.TEST", UserRole.Coordination, "Valid temporary 123", default);
        Assert.Equal(IdentityResult.DuplicateEmail, result);
    }

    [Fact]
    public async Task Create_InvalidTemporaryPassword_IsRejected()
    {
        var f = new Fixture();
        var result = await f.Service.CreateAsync(f.Admin.Id, "person@example.test", UserRole.Coordination, "short", default);
        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Single(f.Accounts);
    }

    [Fact]
    public async Task Create_Coordinator_IsDenied()
    {
        var f = new Fixture();
        f.Admin.Role = UserRole.Coordination;
        var result = await f.Service.CreateAsync(f.Admin.Id, "person@example.test", UserRole.Coordination, "Valid temporary 123", default);
        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Single(f.Accounts);
    }

    private sealed class Fixture : IUserAccountRepository, IIdentityUnitOfWork, IPasswordCredentialService, IClock, ISecurityEventSink
    {
        public Fixture() { Accounts.Add(Admin); Service = new(this, this, this, this, this); }
        public UserAccount Admin { get; } = new() { Id = Guid.NewGuid(), Email = "admin@example.test", Role = UserRole.SuperAdmin, Status = UserAccountStatus.Active, PasswordHash = "hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public List<UserAccount> Accounts { get; } = [];
        public CreateTemporaryUserService Service { get; }
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken token) => Task.FromResult(Accounts.Find(x => x.Id == id));
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken token) => Task.FromResult(Accounts.Find(x => x.Status != UserAccountStatus.Deactivated && string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase)));
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken token) => Task.FromResult<IReadOnlyList<UserAccount>>(Accounts);
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken token) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken token) { Accounts.Add(account); return Task.CompletedTask; }
        public Task UpdateAsync(UserAccount account, CancellationToken token) => throw new NotSupportedException();
        public Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation, CancellationToken token) => operation(token);
        public string Hash(UserAccount account, string password) => "synthetic-hash";
        public PasswordVerificationOutcome Verify(UserAccount account, string passwordHash, string password) => throw new NotSupportedException();
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

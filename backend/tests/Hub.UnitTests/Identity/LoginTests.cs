using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class LoginTests
{
    [Fact]
    public async Task ValidCredentials_CreateServerSession()
    {
        var f = new Fixture();
        var result = await f.Service.LoginAsync("PERSON@example.test", "correct", default);
        Assert.Equal(IdentityResult.Success, result.Result);
        Assert.Equal(f.Account.Id, Assert.Single(f.Sessions).UserId);
        Assert.Equal(f.Account.Id, result.Account?.Id);
    }

    [Theory]
    [InlineData("unknown@example.test", "correct")]
    [InlineData("person@example.test", "wrong")]
    public async Task InvalidCredentials_AreRejectedWithoutCreatingSession(string email, string password)
    {
        var f = new Fixture();
        var result = await f.Service.LoginAsync(email, password, default);
        Assert.Equal(IdentityResult.NotAuthorized, result.Result);
        Assert.Null(result.Account);
        Assert.Empty(f.Sessions);
    }

    [Fact]
    public async Task DeactivatedAccount_IsRejected()
    {
        var f = new Fixture(); f.Account.Status = UserAccountStatus.Deactivated;
        var result = await f.Service.LoginAsync(f.Account.Email, "correct", default);
        Assert.Equal(IdentityResult.NotAuthorized, result.Result);
        Assert.Empty(f.Sessions);
    }

    private sealed class Fixture : IUserAccountRepository, IUserSessionRepository, IIdentityUnitOfWork, IPasswordCredentialService, IClock, ISecurityEventSink
    {
        public Fixture() => Service = new(this, this, this, this, this, this);
        public UserAccount Account { get; } = new() { Id = Guid.NewGuid(), Email = "person@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, PasswordHash = "hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public List<UserSession> Sessions { get; } = [];
        public LoginService Service { get; }
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken token) => Task.FromResult(string.Equals(email, Account.Email, StringComparison.OrdinalIgnoreCase) && Account.Status != UserAccountStatus.Deactivated ? Account : null);
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken token) => throw new NotSupportedException();
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken token) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken token) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken token) => Task.CompletedTask;
        public Task AddAsync(UserSession session, CancellationToken token) { Sessions.Add(session); return Task.CompletedTask; }
        Task<UserSession?> IUserSessionRepository.FindByIdAsync(Guid id, CancellationToken token) => Task.FromResult(Sessions.Find(x => x.Id == id));
        public Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation, CancellationToken token) => operation(token);
        public string Hash(UserAccount account, string password) => "hash";
        public PasswordVerificationOutcome Verify(UserAccount account, string hash, string password) => password == "correct" ? PasswordVerificationOutcome.Success : PasswordVerificationOutcome.Failed;
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

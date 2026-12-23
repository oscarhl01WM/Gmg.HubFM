using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class ReactivateTemporaryUserTests
{
    [Fact]
    public async Task Reactivate_SetsTemporaryCredentialAndRevokesSessions()
    {
        var f = new Fixture();
        f.Target.CanEditAcrossPortfolios = true;
        var result = await f.Service.ReactivateAsync(f.Admin.Id, f.Target.Id, "Temporary secret 123", default);
        Assert.Equal(IdentityResult.Success, result);
        Assert.Equal(UserAccountStatus.Active, f.Target.Status);
        Assert.True(f.Target.MustChangePassword);
        Assert.Equal("new-hash", f.Target.PasswordHash);
        Assert.False(f.Target.CanEditAcrossPortfolios);
        Assert.Equal(f.Target.Id, Assert.Single(f.Revoked));
    }

    [Fact]
    public async Task Reactivate_ConflictingEmail_IsRejected()
    {
        var f = new Fixture();
        f.Other.Email = f.Target.Email.ToUpperInvariant();
        var result = await f.Service.ReactivateAsync(f.Admin.Id, f.Target.Id, "Temporary secret 123", default);
        Assert.Equal(IdentityResult.DuplicateEmail, result);
        Assert.Equal(UserAccountStatus.Deactivated, f.Target.Status);
        Assert.Empty(f.Revoked);
    }

    [Fact]
    public async Task Reactivate_PreviousPassword_IsRejected()
    {
        var f = new Fixture();
        var result = await f.Service.ReactivateAsync(f.Admin.Id, f.Target.Id, "Previous secret 123", default);
        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Equal(UserAccountStatus.Deactivated, f.Target.Status);
    }

    [Fact]
    public async Task Reactivate_InvalidTemporaryPassword_LeavesAccountDeactivated()
    {
        var f = new Fixture();
        var result = await f.Service.ReactivateAsync(f.Admin.Id, f.Target.Id, "short", default);
        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Equal(UserAccountStatus.Deactivated, f.Target.Status);
    }

    private sealed class Fixture : IUserAccountRepository, IIdentityUnitOfWork, IPasswordCredentialService, ISessionRevoker, ISecurityEventSink, IClock
    {
        public Fixture() => Service = new(this, this, this, this, this, this);
        public UserAccount Admin { get; } = Account("admin@example.test", UserRole.SuperAdmin, UserAccountStatus.Active);
        public UserAccount Target { get; } = Account("person@example.test", UserRole.Coordination, UserAccountStatus.Deactivated);
        public UserAccount Other { get; } = Account("other@example.test", UserRole.Coordination, UserAccountStatus.Active);
        public List<Guid> Revoked { get; } = [];
        public ReactivateTemporaryUserService Service { get; }
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        private static UserAccount Account(string email, UserRole role, UserAccountStatus status) => new() { Id = Guid.NewGuid(), Email = email, Role = role, Status = status, PasswordHash = "old-hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken token) => Task.FromResult(new[] { Admin, Target, Other }.FirstOrDefault(x => x.Id == id));
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken token) => Task.FromResult(new[] { Admin, Target, Other }.FirstOrDefault(x => x.Status != UserAccountStatus.Deactivated && string.Equals(x.Email, email, StringComparison.OrdinalIgnoreCase)));
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken token) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken token) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken token) => Task.CompletedTask;
        public Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation, CancellationToken token) => operation(token);
        public string Hash(UserAccount account, string password) => "new-hash";
        public PasswordVerificationOutcome Verify(UserAccount account, string passwordHash, string password) => password == "Previous secret 123" ? PasswordVerificationOutcome.Success : PasswordVerificationOutcome.Failed;
        public Task RevokeAllAsync(Guid accountId, CancellationToken token) { Revoked.Add(accountId); return Task.CompletedTask; }
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

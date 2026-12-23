using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Business.PasswordRecovery;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.PasswordRecovery;

public sealed class ChangePasswordTests
{
    [Fact]
    public async Task ValidChange_UpdatesCredentialAndRevokesAllSessions()
    {
        var fixture = new Fixture();
        fixture.Account.MustChangePassword = true;
        var result = await fixture.Service.ChangeAsync(fixture.Account.Id, "current", "A valid password 123", CancellationToken.None);

        Assert.Equal(IdentityResult.Success, result);
        Assert.Equal("new-hash", fixture.Account.PasswordHash);
        Assert.False(fixture.Account.MustChangePassword);
        Assert.Equal(fixture.Account.Id, Assert.Single(fixture.Revoked));
    }

    [Fact]
    public async Task SamePassword_IsRejectedAndDoesNotClearTemporaryRequirement()
    {
        var fixture = new Fixture();
        fixture.Account.MustChangePassword = true;
        var result = await fixture.Service.ChangeAsync(fixture.Account.Id, "A valid password 123", "A valid password 123", CancellationToken.None);
        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.True(fixture.Account.MustChangePassword);
        Assert.Equal("old-hash", fixture.Account.PasswordHash);
        Assert.Empty(fixture.Revoked);
    }

    [Fact]
    public async Task IncorrectCurrentPassword_DoesNotModifyCredentialOrSessions()
    {
        var fixture = new Fixture();
        var result = await fixture.Service.ChangeAsync(fixture.Account.Id, "wrong", "A valid password 123", CancellationToken.None);

        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Equal("old-hash", fixture.Account.PasswordHash);
        Assert.Empty(fixture.Revoked);
    }

    [Fact]
    public async Task InvalidNewPassword_DoesNotModifyCredentialOrSessions()
    {
        var fixture = new Fixture();
        var result = await fixture.Service.ChangeAsync(fixture.Account.Id, "current", "short", CancellationToken.None);

        Assert.Equal(IdentityResult.InvalidInput, result);
        Assert.Equal("old-hash", fixture.Account.PasswordHash);
        Assert.Empty(fixture.Revoked);
    }

    [Fact]
    public async Task DeactivatedAccount_IsDenied()
    {
        var fixture = new Fixture();
        fixture.Account.Status = UserAccountStatus.Deactivated;
        var result = await fixture.Service.ChangeAsync(fixture.Account.Id, "current", "A valid password 123", CancellationToken.None);

        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Equal("old-hash", fixture.Account.PasswordHash);
        Assert.Empty(fixture.Revoked);
    }

    [Fact]
    public async Task UnknownSessionAccount_IsDenied()
    {
        var fixture = new Fixture();
        var result = await fixture.Service.ChangeAsync(Guid.NewGuid(), "current", "A valid password 123", CancellationToken.None);

        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Empty(fixture.Revoked);
    }

    private sealed class Fixture : IUserAccountRepository, IIdentityUnitOfWork, IPasswordCredentialService, ISessionRevoker, ISecurityEventSink, IClock
    {
        public Fixture() => Service = new ChangePasswordService(this, this, this, this, this, this);

        public UserAccount Account { get; } = new()
        {
            Id = Guid.NewGuid(), Email = "person@example.test", Role = UserRole.Coordination,
            Status = UserAccountStatus.Active, PasswordHash = "old-hash", CreatedAtUtc = DateTimeOffset.UnixEpoch,
        };
        public ChangePasswordService Service { get; }
        public List<Guid> Revoked { get; } = [];
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(id == Account.Id ? Account : null);
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation, CancellationToken cancellationToken) => operation(cancellationToken);
        public string Hash(UserAccount account, string password) => "new-hash";
        public PasswordVerificationOutcome Verify(UserAccount account, string passwordHash, string password) => password is "current" or "A valid password 123" ? PasswordVerificationOutcome.Success : PasswordVerificationOutcome.Failed;
        public Task RevokeAllAsync(Guid accountId, CancellationToken cancellationToken) { Revoked.Add(accountId); return Task.CompletedTask; }
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

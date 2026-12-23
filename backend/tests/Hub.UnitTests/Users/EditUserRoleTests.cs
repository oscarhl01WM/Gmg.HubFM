using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Users;

public sealed class EditUserRoleTests
{
    [Fact]
    public async Task LastActiveSuperAdmin_CannotChangeOwnRole()
    {
        var f = new Fixture();
        var result = await f.Service.ChangeRoleAsync(f.Admin.Id, f.Admin.Id, UserRole.Coordination, default);
        Assert.Equal(IdentityResult.LastActiveSuperAdmin, result);
        Assert.Equal(UserRole.SuperAdmin, f.Admin.Role);
    }

    [Fact]
    public async Task Admin_CanUpdateAnotherAccountWithoutChangingIdentity()
    {
        var f = new Fixture();
        var result = await f.Service.ChangeRoleAsync(f.Admin.Id, f.Other.Id, UserRole.SuperAdmin, default);
        Assert.Equal(IdentityResult.Success, result);
        Assert.Equal(UserRole.SuperAdmin, f.Other.Role);
        Assert.Equal("other@example.test", f.Other.Email);
    }

    [Fact]
    public async Task Coordinator_CannotChangeRole()
    {
        var f = new Fixture();
        var result = await f.Service.ChangeRoleAsync(f.Other.Id, f.Other.Id, UserRole.SuperAdmin, default);
        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Equal(UserRole.Coordination, f.Other.Role);
    }

    [Fact]
    public async Task LeavingCoordinationClearsCrossPortfolioPermission()
    {
        var f = new Fixture();
        f.Other.CanEditAcrossPortfolios = true;

        var result = await f.Service.ChangeRoleAsync(f.Admin.Id, f.Other.Id, UserRole.SuperAdmin, default);

        Assert.Equal(IdentityResult.Success, result);
        Assert.False(f.Other.CanEditAcrossPortfolios);
        Assert.Equal("Account", Assert.Single(f.Events).TargetType);
    }

    private sealed class Fixture : IUserAccountRepository, IIdentityUnitOfWork, ISecurityEventSink, IClock
    {
        public Fixture() => Service = new(this, this, this, this);
        public UserAccount Admin { get; } = new() { Id = Guid.NewGuid(), Email = "admin@example.test", Role = UserRole.SuperAdmin, Status = UserAccountStatus.Active, PasswordHash = "hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public UserAccount Other { get; } = new() { Id = Guid.NewGuid(), Email = "other@example.test", Role = UserRole.Coordination, Status = UserAccountStatus.Active, PasswordHash = "hash", CreatedAtUtc = DateTimeOffset.UnixEpoch };
        public EditUserRoleService Service { get; }
        public List<SecurityEvent> Events { get; } = [];
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken token) => Task.FromResult(id == Admin.Id ? Admin : id == Other.Id ? Other : null);
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken token) => throw new NotSupportedException();
        public Task<IReadOnlyList<UserAccount>> ListAsync(CancellationToken token) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken token) => Task.FromResult(new[] { Admin, Other }.Count(x => x.Role == UserRole.SuperAdmin && x.Status == UserAccountStatus.Active));
        public Task AddAsync(UserAccount account, CancellationToken token) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken token) => Task.CompletedTask;
        public Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation, CancellationToken token) => operation(token);
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) { Events.Add(securityEvent); return Task.CompletedTask; }
    }
}

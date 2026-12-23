using System.Data;
using System.Data.Common;
using Hub.Business.Identity;
using Hub.Business.PasswordRecovery;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Hub.Repositories.Identity;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class AccountFreshnessTests
{
    [Fact]
    public async Task FindById_WhenTrackedAccountIsStale_ReturnsCurrentDetachedAccount()
    {
        var accountId = Guid.NewGuid();
        await using var db = CreateContext(accountId);
        var stale = CreateAccount(accountId, UserAccountStatus.Active);
        db.Accounts.Attach(stale);

        var account = await new UserAccountRepository(db).FindByIdAsync(accountId, CancellationToken.None);

        Assert.NotNull(account);
        Assert.NotSame(stale, account);
        Assert.Equal(UserAccountStatus.Deactivated, account.Status);
        Assert.True(account.CanEditAcrossPortfolios);
        Assert.Equal(EntityState.Detached, db.Entry(account).State);
        Assert.Equal(UserAccountStatus.Active, stale.Status);
    }

    [Fact]
    public async Task ChangePassword_WhenAccountWasDeactivatedAfterAuthentication_DeniesChange()
    {
        var accountId = Guid.NewGuid();
        await using var db = CreateContext(accountId);
        var stale = CreateAccount(accountId, UserAccountStatus.Active);
        db.Accounts.Attach(stale);
        var dependencies = new Dependencies();
        var service = new ChangePasswordService(
            new UserAccountRepository(db), dependencies, dependencies, dependencies, dependencies, dependencies);

        var result = await service.ChangeAsync(accountId, "Current1", "NewPassword1", CancellationToken.None);

        Assert.Equal(IdentityResult.NotAuthorized, result);
        Assert.Equal(UserAccountStatus.Active, stale.Status);
        Assert.Equal(EntityState.Unchanged, db.Entry(stale).State);
        Assert.False(dependencies.PasswordChanged);
        Assert.False(dependencies.SessionsRevoked);
    }

    [Fact]
    public async Task ChangePassword_WhenAccountRemainsActive_UpdatesDetachedAccount()
    {
        var accountId = Guid.NewGuid();
        await using var db = CreateContext(accountId, UserAccountStatus.Active);
        var accounts = new UserAccountRepository(db);
        var authenticatedAccount = await accounts.FindByIdAsync(accountId, CancellationToken.None);
        Assert.NotNull(authenticatedAccount);
        Assert.Equal(EntityState.Detached, db.Entry(authenticatedAccount).State);

        var dependencies = new Dependencies();
        var service = new ChangePasswordService(accounts, dependencies, dependencies, dependencies, dependencies, dependencies);
        var result = await service.ChangeAsync(accountId, "Current1", "NewPassword1", CancellationToken.None);

        Assert.Equal(IdentityResult.Success, result);
        Assert.True(dependencies.PasswordChanged);
        Assert.True(dependencies.SessionsRevoked);
        var updated = Assert.Single(db.ChangeTracker.Entries<UserAccount>());
        Assert.Equal(EntityState.Modified, updated.State);
        Assert.Equal("new-hash", updated.Entity.PasswordHash);
        Assert.Equal(UserAccountStatus.Active, updated.Entity.Status);
        Assert.True(updated.Entity.CanEditAcrossPortfolios);
    }

    private static HubDbContext CreateContext(Guid accountId, UserAccountStatus status = UserAccountStatus.Deactivated)
    {
        var options = new DbContextOptionsBuilder<HubDbContext>()
            .UseSqlServer("Server=unused;Database=unused;Integrated Security=true;TrustServerCertificate=true")
            .AddInterceptors(new SuppressedConnection(), new AccountReader(accountId, status))
            .Options;
        return new HubDbContext(options);
    }

    private static UserAccount CreateAccount(Guid id, UserAccountStatus status) => new()
    {
        Id = id,
        Email = "person@example.test",
        Role = UserRole.Coordination,
        Status = status,
        PasswordHash = "synthetic-hash",
        CreatedAtUtc = DateTimeOffset.UnixEpoch,
    };

    // El proveedor ejecuta su consulta, pero el lector simula la fila actual sin conectarse a SQL Server.
    private sealed class SuppressedConnection : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result,
            CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(InterceptionResult.Suppress());
    }

    private sealed class AccountReader(Guid accountId, UserAccountStatus status) : DbCommandInterceptor
    {
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            var table = new DataTable();
            table.Columns.Add("Id", typeof(Guid));
            table.Columns.Add("CanEditAcrossPortfolios", typeof(bool));
            table.Columns.Add("CreatedAtUtc", typeof(DateTimeOffset));
            table.Columns.Add("CreatedByUserId", typeof(Guid));
            table.Columns.Add("Email", typeof(string));
            table.Columns.Add("MustChangePassword", typeof(bool));
            table.Columns.Add("PasswordHash", typeof(string));
            table.Columns.Add("Role", typeof(int));
            table.Columns.Add("Status", typeof(int));
            table.Rows.Add(accountId, true, DateTimeOffset.UnixEpoch, DBNull.Value, "person@example.test",
                false, "synthetic-hash", (int)UserRole.Coordination, (int)status);
            return ValueTask.FromResult(InterceptionResult<DbDataReader>.SuppressWithResult(table.CreateDataReader()));
        }
    }

    private sealed class Dependencies : IIdentityUnitOfWork, IPasswordCredentialService, ISessionRevoker, ISecurityEventSink, IClock
    {
        public bool PasswordChanged { get; private set; }
        public bool SessionsRevoked { get; private set; }
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public Task<IdentityResult> ExecuteAtomicallyAsync(Func<CancellationToken, Task<IdentityResult>> operation, CancellationToken cancellationToken) => operation(cancellationToken);
        public string Hash(UserAccount account, string password) { PasswordChanged = true; return "new-hash"; }
        public PasswordVerificationOutcome Verify(UserAccount account, string passwordHash, string password) => PasswordVerificationOutcome.Success;
        public Task RevokeAllAsync(Guid accountId, CancellationToken cancellationToken) { SessionsRevoked = true; return Task.CompletedTask; }
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

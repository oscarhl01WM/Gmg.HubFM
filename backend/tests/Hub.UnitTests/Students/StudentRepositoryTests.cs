using System.Data;
using Hub.Business.Students;
using Hub.Api.Students;
using Hub.Models.Students;
using Hub.Repositories.Persistence;
using Hub.Repositories.Students;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentRepositoryTests
{
    [Fact]
    public async Task ExternalIdsTooLong_FailWithoutOpeningConnection()
    {
        using var db = CreateContext();
        var repository = new StudentRepository(db);
        var longId = new string('x', 451);
        Assert.Equal(StudentSyncOutcome.Failed, await repository.SynchronizeAsync(new StudentIdentity(longId, "contact"), default));
        Assert.Equal(StudentSyncOutcome.Failed, await repository.SynchronizeAsync(new StudentIdentity("deal", longId), default));
        Assert.Equal(ConnectionState.Closed, db.Database.GetDbConnection().State);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task InvalidStudentId_DoesNotOpenConnection(string? id)
    {
        using var db = CreateContext();
        Assert.Null(await new StudentRepository(db).FindByStudentIdAsync(id!, default));
        Assert.Equal(ConnectionState.Closed, db.Database.GetDbConnection().State);
    }

    [Fact]
    public async Task SyncLockCheck_RequiresAnActiveTransaction()
    {
        using var db = CreateContext();
        await Assert.ThrowsAsync<InvalidOperationException>(() => SqlStudentSyncLock.EnsureHeldAsync(db, default));
        Assert.Equal(ConnectionState.Closed, db.Database.GetDbConnection().State);
    }

    private static HubDbContext CreateContext() => new(new DbContextOptionsBuilder<HubDbContext>()
        .UseSqlServer("Server=localhost;Database=design;Integrated Security=true;TrustServerCertificate=true").Options);
}

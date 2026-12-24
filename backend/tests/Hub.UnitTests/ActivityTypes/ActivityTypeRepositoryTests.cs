using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using Hub.Repositories.ActivityTypes;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypeRepositoryTests
{
    [Fact]
    public async Task CreatesAndReadsTypeAndReservations()
    {
        await using var db = Context();
        var repository = new ActivityTypeRepository(db);
        var type = TypeWithRemote("Programa", "programa", "curso");

        Assert.Equal(ActivityTypeWriteResult.Saved, await repository.CreateAsync(type, ["curso"], default));
        Assert.Equal(type.Id, (await repository.FindByIdAsync(type.Id, default))!.Id);
        Assert.Equal(type.Id, Assert.Single(await repository.ListAsync(default)).Id);
        var reservation = Assert.Single(await db.RemotePropertyReservations.ToListAsync());
        Assert.Equal(type.Id, reservation.ActivityTypeId);
        Assert.Equal("curso", reservation.InternalName);
    }

    [Theory]
    [InlineData("PROGRAMA", "otro")]
    [InlineData("Otro", "PROGRAMA")]
    public async Task RejectsDuplicateTypeNames(string name, string internalName)
    {
        await using var db = Context();
        var repository = new ActivityTypeRepository(db);
        await repository.CreateAsync(new ActivityType(Guid.NewGuid(), "Programa", "programa", "text"), [], default);

        var result = await repository.CreateAsync(new ActivityType(Guid.NewGuid(), name, internalName, "text"), [], default);

        Assert.Equal(ActivityTypeWriteResult.DuplicateType, result);
        Assert.Single(await db.ActivityTypes.ToListAsync());
    }

    [Fact]
    public async Task RejectsRemoteReservationAlreadyUsedByAnotherTypeWithoutSavingNewType()
    {
        await using var db = Context();
        var repository = new ActivityTypeRepository(db);
        await repository.CreateAsync(TypeWithRemote("Primero", "primero", "curso"), ["curso"], default);

        var result = await repository.CreateAsync(TypeWithRemote("Segundo", "segundo", "CURSO"), ["CURSO"], default);

        Assert.Equal(ActivityTypeWriteResult.DuplicateRemoteProperty, result);
        Assert.Single(await db.ActivityTypes.ToListAsync());
        Assert.Single(await db.RemotePropertyReservations.ToListAsync());
    }

    [Fact]
    public async Task RejectsRepeatedRemoteNamesWithinOneTypeWithoutSaving()
    {
        await using var db = Context();
        var repository = new ActivityTypeRepository(db);
        var result = await repository.CreateAsync(new ActivityType(Guid.NewGuid(), "Primero", "primero", "text"), ["curso", "CURSO"], default);

        Assert.Equal(ActivityTypeWriteResult.DuplicateRemoteProperty, result);
        Assert.Empty(await db.ActivityTypes.ToListAsync());
        Assert.Empty(await db.RemotePropertyReservations.ToListAsync());
    }

    [Fact]
    public async Task RejectsReservationsThatDoNotMatchTheConfiguredRemoteProperties()
    {
        await using var db = Context();
        var repository = new ActivityTypeRepository(db);
        var type = TypeWithRemote("Primero", "primero", "curso");

        await Assert.ThrowsAsync<ArgumentException>(() => repository.CreateAsync(type, ["otra"], default));
        Assert.Empty(await db.ActivityTypes.ToListAsync());
        Assert.Empty(await db.RemotePropertyReservations.ToListAsync());
    }

    [Fact]
    public async Task StaleVersionIsReturnedAsConflict()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .AddInterceptors(new ConcurrencyFailure()).Options;
        await using var db = new HubDbContext(options);
        var type = new ActivityType(Guid.NewGuid(), "Primero", "primero", "text");

        var result = await new ActivityTypeRepository(db).UpdateAsync(type, [1], default);

        Assert.Equal(ActivityTypeWriteResult.VersionConflict, result);
        Assert.Equal(EntityState.Detached, db.Entry(type).State);
    }

    [Fact]
    public async Task FailedWriteDoesNotLeaveTypeOrReservationTrackedOrSaved()
    {
        var databaseName = Guid.NewGuid().ToString();
        var failingOptions = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(databaseName)
            .AddInterceptors(new WriteFailure()).Options;
        await using (var db = new HubDbContext(failingOptions))
        {
            var type = TypeWithRemote("Primero", "primero", "curso");
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new ActivityTypeRepository(db).CreateAsync(type, ["curso"], default));
            Assert.Empty(db.ChangeTracker.Entries());
        }
        await using var verify = new HubDbContext(new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(databaseName).Options);
        Assert.Empty(await verify.ActivityTypes.ToListAsync());
        Assert.Empty(await verify.RemotePropertyReservations.ToListAsync());
    }

    private static ActivityType TypeWithRemote(string name, string internalName, string remote) =>
        new(Guid.NewGuid(), name, internalName, "text",
            [new SpecialProperty(Guid.NewGuid(), "Campo", "text", false, true, remote, null)]);

    private static HubDbContext Context() => new(new DbContextOptionsBuilder<HubDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private sealed class ConcurrencyFailure : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            throw new DbUpdateConcurrencyException("Conflicto simulado.");
    }

    private sealed class WriteFailure : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Fallo simulado antes de guardar.");
    }
}

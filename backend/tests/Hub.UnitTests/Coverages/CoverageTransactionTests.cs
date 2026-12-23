using Hub.Business.Coverages;
using Hub.Business.Identity;
using Hub.Models.Identity;
using Hub.Models.Coverages;
using Hub.Repositories.Coverages;
using Hub.Repositories.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Coverages;

public sealed class CoverageTransactionTests
{
    [Fact]
    public async Task CoverageMutationIsNotAttemptedWhenUnitOfWorkFailsBeforeExecution()
    {
        var fixture = new CoverageTestFixture();
        var owner = fixture.AddAccount();
        var delegated = fixture.AddAccount();
        var service = new ManageCoverageService(fixture, fixture, new RejectingUnitOfWork(), fixture, fixture,
            new LocalDateProvider(fixture));
        var result = await service.CreateAsync(owner.Id,
            new(owner.Id, delegated.Id, new(2026, 12, 23), new(2026, 12, 24)), default);
        Assert.Equal(CoverageResultCode.Conflict, result.Code);
        Assert.Empty(fixture.Coverages);
        Assert.Empty(fixture.Changes);
    }

    [Fact]
    public async Task AuditFailureRollsBackTheSimulatedTransaction()
    {
        var fixture = new CoverageTestFixture();
        var owner = fixture.AddAccount();
        var delegated = fixture.AddAccount();
        var service = new ManageCoverageService(fixture, fixture, new SimulatedRollbackUnitOfWork(fixture),
            new FailingEventSink(), fixture, new LocalDateProvider(fixture));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CreateAsync(owner.Id,
            new(owner.Id, delegated.Id, new(2026, 12, 23), new(2026, 12, 24)), default));
        Assert.Empty(fixture.Coverages);
        Assert.Empty(fixture.Changes);
    }

    [Fact]
    public async Task UnitOfWorkClearsTrackedChangesOnAuditFailure()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        await using var db = new HubDbContext(options);
        var uow = new CoverageUnitOfWork(db);
        var owner = Guid.NewGuid();
        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.ExecuteAsync<CoverageDto>(token =>
        {
            db.Coverages.Add(new Coverage(owner, Guid.NewGuid(), owner, new(2026, 1, 1), new(2026, 1, 2), DateTimeOffset.UnixEpoch));
            throw new InvalidOperationException("audit unavailable");
        }, default));
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Empty(await db.Coverages.ToListAsync());
    }

    [Fact]
    public async Task UnitOfWorkMapsSimulatedConcurrencyFailureToConflict()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        await using var db = new HubDbContext(options);
        var result = await new CoverageUnitOfWork(db).ExecuteAsync<CoverageDto>(token => throw new DbUpdateConcurrencyException(), default);
        Assert.Equal(CoverageResultCode.Conflict, result.Code);
    }

    [Fact]
    public async Task UnitOfWorkDoesNotTreatOtherWrappedFailuresAsDeadlocks()
    {
        var options = new DbContextOptionsBuilder<HubDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)).Options;
        await using var db = new HubDbContext(options);
        var error = new InvalidOperationException("write failed", new DbUpdateException("database failed", new TimeoutException()));

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new CoverageUnitOfWork(db).ExecuteAsync<CoverageDto>(_ => throw error, default));

        Assert.Same(error, thrown);
        Assert.Empty(db.ChangeTracker.Entries());
    }
    private sealed class FailingEventSink : ISecurityEventSink
    {
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken) => throw new InvalidOperationException("audit unavailable");
    }

    private sealed class SimulatedRollbackUnitOfWork(CoverageTestFixture fixture) : ICoverageUnitOfWork
    {
        public async Task<CoverageResult<T>> ExecuteAsync<T>(Func<CancellationToken, Task<CoverageResult<T>>> operation,
            CancellationToken cancellationToken)
        {
            try { return await operation(cancellationToken); }
            catch { fixture.Coverages.Clear(); fixture.Changes.Clear(); throw; }
        }
    }
    private sealed class RejectingUnitOfWork : ICoverageUnitOfWork
    {
        public Task<CoverageResult<T>> ExecuteAsync<T>(Func<CancellationToken, Task<CoverageResult<T>>> operation,
            CancellationToken cancellationToken) => Task.FromResult(CoverageResult<T>.Failure(CoverageResultCode.Conflict));
    }
}

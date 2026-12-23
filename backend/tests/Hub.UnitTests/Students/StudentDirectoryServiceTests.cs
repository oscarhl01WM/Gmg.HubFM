using Hub.Business.Authorization;
using Hub.Business.Identity;
using Hub.Business.Students;
using Hub.Models.Enums;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentDirectoryServiceTests
{
    [Theory]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.Coordination)]
    public async Task BothActiveRolesCanReadAnyStudentAndFilterByState(UserRole role)
    {
        var active = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var graduated = new StudentReference(Guid.NewGuid(), "deal-b", "contact-b");
        var data = new FakeData([active, graduated]);
        var actor = data.AddAccount(role);
        data.States["deal-a"] = "Activo";
        data.States["deal-b"] = "Egresado";
        var service = CreateService(data);

        var result = await service.ListAsync(actor.Id, "Activo", 1, default);

        var student = Assert.Single(result.Items);
        Assert.Equal(active.Id, student.Id);
        Assert.Equal("Nombre", student.Name);
        Assert.Equal("Coordinación", student.Coordination);
        Assert.Equal(1, result.Total);
        Assert.Equal(1, data.ProfileReads);
        Assert.NotNull(await service.GetAsync(actor.Id, graduated.Id, default));
        Assert.Empty(data.Events);
    }

    [Fact]
    public async Task DeniedListAuthorizationDoesNotReadHubSpotStateOrProfile()
    {
        var reference = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = new FakeData([reference]);
        var unsupportedActor = data.AddAccount((UserRole)99);

        var result = await CreateService(data).ListAsync(unsupportedActor.Id, "Activo", 1, default);

        Assert.Empty(result.Items);
        Assert.Equal(0, data.StateReads);
        Assert.Equal(0, data.ProfileReads);
        var denied = Assert.Single(data.Events);
        Assert.Equal(SecurityEventAction.BusinessReadDenied, denied.Action);
        Assert.Equal(reference.Id.ToString("D"), denied.TargetId);
    }

    [Fact]
    public async Task OutOfPipelineOrArchivedStudentsDoNotAppearOrOpen()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = new FakeData([student]);
        var actor = data.AddAccount(UserRole.Coordination);
        data.States["deal-a"] = null;
        var service = CreateService(data);

        Assert.Empty((await service.ListAsync(actor.Id, "Activo", 1, default)).Items);
        Assert.Null(await service.GetAsync(actor.Id, student.Id, default));
        Assert.Equal(0, data.ProfileReads);
    }

    [Fact]
    public async Task PaginationReadsOnlyTheProfilesOnTheRequestedPage()
    {
        var references = Enumerable.Range(0, 23).Select(i => new StudentReference(Guid.NewGuid(), $"deal-{i}", $"contact-{i}")).ToArray();
        var data = new FakeData(references);
        var actor = data.AddAccount(UserRole.SuperAdmin);
        foreach (var reference in references) data.States[reference.HubspotDealId] = "Activo";

        var result = await CreateService(data).ListAsync(actor.Id, "Activo", 2, default);

        Assert.Equal(23, result.Total);
        Assert.Equal(2, result.TotalPages);
        Assert.Equal(3, result.Items.Count);
        Assert.Equal(3, data.ProfileReads);
    }

    [Fact]
    public async Task InvalidStateAndIncompleteCrmReadFailWithoutPretendingToBeEmpty()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = new FakeData([student]) { FailReads = true };
        var actor = data.AddAccount(UserRole.SuperAdmin);
        var service = CreateService(data);

        await Assert.ThrowsAsync<ArgumentException>(() => service.ListAsync(actor.Id, "otro", 1, default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ListAsync(actor.Id, "Activo", 1, default));
    }

    private static StudentDirectoryService CreateService(FakeData data)
    {
        var authorization = new BusinessAuthorizationService(data, data, data, data);
        return new StudentDirectoryService(data, data, data, authorization,
            new BusinessBatchAuthorizationService(authorization));
    }

    private sealed class FakeData(IReadOnlyList<StudentReference> items) : IStudentDirectoryRepository,
        IStudentStateReader, IStudentProfileReader, IUserAccountRepository, ICoverageAuthorizationReader,
        ISecurityEventSink, IClock
    {
        private readonly Dictionary<Guid, UserAccount> _accounts = [];
        public Dictionary<string, string?> States { get; } = new();
        public List<SecurityEvent> Events { get; } = [];
        public int RepositoryReads { get; private set; }
        public int StateReads { get; private set; }
        public int ProfileReads;
        public bool FailReads { get; init; }
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;

        public UserAccount AddAccount(UserRole role)
        {
            var account = new UserAccount
            {
                Id = Guid.NewGuid(), Email = $"{Guid.NewGuid():N}@example.test", Role = role,
                Status = UserAccountStatus.Active, PasswordHash = "synthetic-hash", CreatedAtUtc = UtcNow,
            };
            _accounts.Add(account.Id, account);
            return account;
        }

        Task<IReadOnlyList<StudentReference>> IStudentDirectoryRepository.ListAsync(CancellationToken cancellationToken)
        {
            RepositoryReads++;
            return Task.FromResult(items);
        }

        public Task<StudentReference?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(items.SingleOrDefault(item => item.Id == id));

        public Task<string?> ReadStateAsync(string id, CancellationToken cancellationToken)
        {
            StateReads++;
            return FailReads ? throw new InvalidOperationException("error simulado") : Task.FromResult(States.GetValueOrDefault(id));
        }

        public Task<IReadOnlyDictionary<string, string?>> ReadStatesAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
        {
            StateReads += ids.Count;
            return FailReads ? throw new InvalidOperationException("error simulado")
                : Task.FromResult<IReadOnlyDictionary<string, string?>>(ids.Distinct(StringComparer.Ordinal)
                    .ToDictionary(id => id, id => States.GetValueOrDefault(id), StringComparer.Ordinal));
        }

        public Task<StudentProfile> ReadAsync(string deal, string contact, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref ProfileReads);
            return Task.FromResult(new StudentProfile("Nombre", "identidad sintética", "Especialidad", null, true, "Coordinación"));
        }

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(_accounts.GetValueOrDefault(id));
        public Task<UserAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<IReadOnlyList<UserAccount>> IUserAccountRepository.ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountActiveSuperAdminsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(UserAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<CoverageAuthorizationMatch?> FindActiveCoverageAsync(Guid delegateAccountId, Guid portfolioOwnerAccountId, DateOnly localDate,
            CancellationToken cancellationToken) => Task.FromResult<CoverageAuthorizationMatch?>(null);
        public Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
        {
            Events.Add(securityEvent);
            return Task.CompletedTask;
        }
    }
}

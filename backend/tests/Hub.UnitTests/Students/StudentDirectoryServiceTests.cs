using Hub.Business.Authorization;
using Hub.Business.Identity;
using Hub.Business.Students;
using Hub.Models.Identity;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentDirectoryServiceTests
{
    private const string SessionEmail = "coord@example.test";

    [Theory]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.Coordination)]
    public async Task BothRolesCanReadStudentProfilesAndFilterByState(UserRole role)
    {
        var active = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var graduated = new StudentReference(Guid.NewGuid(), "deal-b", "contact-b");
        var data = CreateData(active, graduated);
        data.States["deal-a"] = "Activo";
        data.States["deal-b"] = "Egresado";
        data.Profiles["deal-a"] = Profile("Nombre", "Apellido", "Coordinación", "owner-a");
        data.Profiles["deal-b"] = Profile("Otra", "Persona", "Otra coordinación", "owner-b");

        var result = await CreateService(data).ListAsync(data.ActorId(role), role, "Activo", 1, null, null, SessionEmail, default);

        var student = Assert.Single(result.Items);
        Assert.Equal(active.Id, student.Id);
        Assert.Equal("Nombre Apellido", student.Name);
        Assert.Equal("Coordinación", student.Coordination);
        Assert.Equal(1, result.Total);
        Assert.Equal(2, data.ProfileReads);
        Assert.Equal(2, data.DirectoryReads);
        Assert.Equal(new[] { "Coordinación", "Otra coordinación" }, result.CoordinationOptions);
        Assert.Equal(role == UserRole.Coordination ? "Coordinación" : null, result.SelectedCoordination);
        Assert.NotNull(await CreateService(data).GetAsync(data.ActorId(role), graduated.Id, default));
        Assert.Equal(3, data.ProfileReads);
        Assert.Equal(2, data.DirectoryReads);
        Assert.Equal(role == UserRole.Coordination ? 1 : 0, data.OwnerLookupEmails.Count);
        Assert.Empty(data.Events);
    }

    [Fact]
    public async Task CoordinationDefaultsToTheOwnerResolvedFromSessionEmail()
    {
        var own = new StudentReference(Guid.NewGuid(), "deal-own", "contact-own");
        var other = new StudentReference(Guid.NewGuid(), "deal-other", "contact-other");
        var data = CreateData(own, other);
        data.Owner = new StudentOwner("owner-a", "Coordinación A", SessionEmail);
        data.States["deal-own"] = "Activo";
        data.States["deal-other"] = "Activo";
        data.Profiles["deal-own"] = Profile("Propio", "Apellido", "Coordinación A", "owner-a");
        data.Profiles["deal-other"] = Profile("Otro", "Apellido", "Coordinación B", "owner-b");
        var service = CreateService(data);

        var defaultResult = await service.ListAsync(data.ActorId(UserRole.Coordination), UserRole.Coordination, "Activo", 1, null, null, SessionEmail, default);
        var selectedResult = await service.ListAsync(data.ActorId(UserRole.Coordination), UserRole.Coordination, "Activo", 1, null, "Coordinación B", SessionEmail, default);

        Assert.Equal(own.Id, Assert.Single(defaultResult.Items).Id);
        Assert.Equal("Coordinación A", defaultResult.SelectedCoordination);
        Assert.Equal(other.Id, Assert.Single(selectedResult.Items).Id);
        Assert.Equal("Coordinación B", selectedResult.SelectedCoordination);
        Assert.All(data.OwnerLookupEmails, email => Assert.Equal(SessionEmail, email));
    }

    [Fact]
    public async Task SuperAdminStartsWithoutCoordinationFilterAndCanSelectOne()
    {
        var first = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var second = new StudentReference(Guid.NewGuid(), "deal-b", "contact-b");
        var data = CreateData(first, second);
        data.States["deal-a"] = "Activo";
        data.States["deal-b"] = "Activo";
        data.Profiles["deal-a"] = Profile("Uno", "Apellido", "Coordinación A", "owner-a");
        data.Profiles["deal-b"] = Profile("Dos", "Apellido", "Coordinación B", "owner-b");
        var service = CreateService(data);

        var all = await service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1, null, null, null, default);
        var selected = await service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1, null, "Coordinación B", null, default);

        Assert.Equal(2, all.Items.Count);
        Assert.Null(all.SelectedCoordination);
        Assert.Equal(second.Id, Assert.Single(selected.Items).Id);
        Assert.Empty(data.OwnerLookupEmails);
    }

    [Fact]
    public async Task AppliesTextFiltersToTheirOwnColumnsWithoutDistinguishingCase()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = CreateData(student);
        data.States["deal-a"] = "Activo";
        data.Profiles["deal-a"] = new StudentProfile(
            "Nombre buscable", "Apellido buscable", "CedulaBuscable", "persona@example.test", "8000",
            "EspecialidadBuscable", null, null, "CoordinacionBuscable", "owner-a");
        var service = CreateService(data);

        var queries = new Dictionary<string, string>[]
        {
            new() { ["name"] = "NOMBRE BUSCABLE" },
            new() { ["identification"] = "cedulabuscable" },
            new() { ["specialty"] = "ESPECIALIDADBUSCABLE" },
            new() { ["name"] = "apellido buscable", ["identification"] = "CedulaBuscable" }
        };
        foreach (var query in queries)
        {
            var result = await service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1, query, null, null, default);
            Assert.Equal(student.Id, Assert.Single(result.Items).Id);
        }

        var unmatched = await service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1,
            new Dictionary<string, string> { ["name"] = "nombre", ["identification"] = "no existe" }, null, null, default);
        Assert.Empty(unmatched.Items);

        var emptyFilter = await service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1,
            new Dictionary<string, string> { ["name"] = "  " }, null, null, default);
        Assert.Equal(student.Id, Assert.Single(emptyFilter.Items).Id);
    }

    [Fact]
    public async Task RejectsFiltersForHiddenOrNonTextColumns()
    {
        var data = CreateData();
        var service = CreateService(data);

        await Assert.ThrowsAsync<ArgumentException>(() => service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1,
            new Dictionary<string, string> { ["id"] = "internal" }, null, null, default));
        await Assert.ThrowsAsync<ArgumentException>(() => service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1,
            new Dictionary<string, string> { ["coordination"] = "Coordinación" }, null, null, default));
    }

    [Fact]
    public async Task ProfileReturnsTheCombinedFirstAndLastName()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = CreateData(student);
        data.States["deal-a"] = "Activo";
        data.Profiles["deal-a"] = Profile("Nombre", "Apellido", "Coordinación", "owner-a");

        var profile = await CreateService(data).GetAsync(data.ActorId(UserRole.SuperAdmin), student.Id, default);

        Assert.NotNull(profile);
        Assert.Equal("Nombre Apellido", profile.Name);
        Assert.Equal("student@example.test", profile.Email);
        Assert.Equal("8000", profile.Phone);
    }

    [Fact]
    public async Task AppliesSearchBeforePaginationAcrossTheFullStateResult()
    {
        var references = Enumerable.Range(0, 23)
            .Select(index => new StudentReference(Guid.NewGuid(), $"deal-{index}", $"contact-{index}")).ToArray();
        var data = CreateData(references);
        foreach (var reference in references)
        {
            data.States[reference.HubspotDealId] = "Activo";
            data.Profiles[reference.HubspotDealId] = Profile("Nombre", "Apellido", "Coordinación", "owner-a");
        }
        data.Profiles["deal-22"] = Profile("Coincidencia", "Fuera de página", "Coordinación", "owner-a");

        var result = await CreateService(data).ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1,
            new Dictionary<string, string> { ["name"] = "fuera de página" }, null, null, default);

        Assert.Equal(references[22].Id, Assert.Single(result.Items).Id);
        Assert.Equal(1, result.Total);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(23, data.ProfileReads);
    }

    [Fact]
    public async Task CoordinationOptionsIncludeOwnersForOtherStatuses()
    {
        var active = new StudentReference(Guid.NewGuid(), "deal-active", "contact-active");
        var graduated = new StudentReference(Guid.NewGuid(), "deal-graduated", "contact-graduated");
        var data = CreateData(active, graduated);
        data.States["deal-active"] = "Activo";
        data.States["deal-graduated"] = "Egresado";
        data.Profiles["deal-active"] = Profile("Activo", "Persona", "Coordinación A", "owner-a");
        data.Profiles["deal-graduated"] = Profile("Egresado", "Persona", "Coordinación B", "owner-b");

        var result = await CreateService(data).ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1, null, null, null, default);

        Assert.Equal(new[] { "Coordinación A", "Coordinación B" }, result.CoordinationOptions);
        Assert.Single(result.Items);
    }

    [Fact]
    public async Task MissingCoordinationOwnerFailsClosed()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = CreateData(student);
        data.Owner = null;

        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateService(data)
            .ListAsync(data.ActorId(UserRole.Coordination), UserRole.Coordination, "Activo", 1, null, null, SessionEmail, default));
    }

    [Fact]
    public async Task EmptyDirectoryPreservesCoordinationDefaultAfterAuthorizingActor()
    {
        var data = CreateData();

        var result = await CreateService(data).ListAsync(data.ActorId(UserRole.Coordination),
            UserRole.Coordination, "Activo", 1, null, null, SessionEmail, default);

        Assert.Empty(result.Items);
        Assert.Equal("Coordinación", result.SelectedCoordination);
        Assert.Equal(new[] { "Coordinación" }, result.CoordinationOptions);
        Assert.Empty(data.Events);
    }

    [Fact]
    public async Task EmptyDirectoryDoesNotResolveOwnerForDeniedActor()
    {
        var data = CreateData();

        var result = await CreateService(data).ListAsync(Guid.NewGuid(), UserRole.Coordination,
            "Activo", 1, null, null, SessionEmail, default);

        Assert.Empty(result.Items);
        Assert.Empty(data.OwnerLookupEmails);
        Assert.Equal(SecurityEventAction.BusinessReadDenied, Assert.Single(data.Events).Action);
    }

    [Fact]
    public async Task DeniedListAuthorizationDoesNotReadHubSpotStateOrProfile()
    {
        var reference = new StudentReference(Guid.NewGuid(), "deal-denied", "contact-denied");
        var data = CreateData(reference);
        var result = await CreateService(data).ListAsync(Guid.NewGuid(), UserRole.SuperAdmin,
            "Activo", 1, null, null, null, default);

        Assert.Empty(result.Items);
        Assert.Equal(0, data.StateReads);
        Assert.Equal(0, data.ProfileReads);
        Assert.Empty(data.OwnerLookupEmails);
        var denied = Assert.Single(data.Events);
        Assert.Equal(SecurityEventAction.BusinessReadDenied, denied.Action);
        Assert.Equal(reference.Id.ToString("D"), denied.TargetId);
    }

    [Fact]
    public async Task DeniedProfileAuthorizationDoesNotReadStudentOrHubSpot()
    {
        var reference = new StudentReference(Guid.NewGuid(), "deal-denied", "contact-denied");
        var data = CreateData(reference);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            CreateService(data).GetAsync(Guid.NewGuid(), reference.Id, default));

        Assert.Equal(0, data.FindReads);
        Assert.Equal(0, data.StateReads);
        Assert.Equal(0, data.ProfileReads);
        Assert.Equal(SecurityEventAction.BusinessReadDenied, Assert.Single(data.Events).Action);
    }

    [Fact]
    public async Task InactiveAccountIsDeniedAndAuditedBeforeCrmReads()
    {
        var reference = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = CreateData(reference);
        data.ActorStatus = UserAccountStatus.Deactivated;

        var result = await CreateService(data).ListAsync(data.ActorId(UserRole.Coordination),
            UserRole.Coordination, "Activo", 1, null, null, SessionEmail, default);

        Assert.Empty(result.Items);
        Assert.Equal(0, data.StateReads);
        Assert.Equal(0, data.ProfileReads);
        Assert.Empty(data.OwnerLookupEmails);
        Assert.Equal(SecurityEventAction.BusinessReadDenied, Assert.Single(data.Events).Action);
    }

    [Fact]
    public async Task OutOfPipelineOrArchivedStudentsDoNotAppearOrOpen()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = CreateData(student);
        data.States["deal-a"] = null;

        var service = CreateService(data);

        Assert.Empty((await service.ListAsync(data.ActorId(UserRole.Coordination), UserRole.Coordination, "Activo", 1, null, null, SessionEmail, default)).Items);
        Assert.Null(await service.GetAsync(data.ActorId(UserRole.SuperAdmin), student.Id, default));
        Assert.Equal(0, data.ProfileReads);
    }

    [Fact]
    public async Task InvalidStateAndIncompleteCrmReadFailWithoutPretendingToBeEmpty()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = CreateData(student);
        data.FailReads = true;
        data.States["deal-a"] = "Activo";
        var service = CreateService(data);

        await Assert.ThrowsAsync<ArgumentException>(() => service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "otro", 1, null, null, null, default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ListAsync(data.ActorId(UserRole.SuperAdmin), UserRole.SuperAdmin, "Activo", 1, null, null, null, default));
    }

    private static StudentProfile Profile(string firstName, string lastName, string coordination, string ownerId) =>
        new(firstName, lastName, "Identificación", "student@example.test", "8000", "Especialidad", null,
            true, coordination, ownerId);

    private static FakeData CreateData(params StudentReference[] references) => new(references);

    private static StudentDirectoryService CreateService(FakeData data)
    {
        var authorization = new BusinessAuthorizationService(data, data, data, data);
        return new StudentDirectoryService(data, data, data, data, authorization,
            new BusinessBatchAuthorizationService(authorization));
    }

    private sealed class FakeData(IReadOnlyList<StudentReference> items) : IStudentDirectoryRepository,
        IStudentStateReader, IStudentProfileReader, IStudentOwnerLookup, IUserAccountRepository,
        ICoverageAuthorizationReader, ISecurityEventSink, IClock
    {
        private readonly Guid _adminId = Guid.NewGuid();
        private readonly Guid _coordinationId = Guid.NewGuid();
        public int StateReads { get; private set; }
        public int FindReads { get; private set; }
        public UserAccountStatus ActorStatus { get; set; } = UserAccountStatus.Active;
        public List<SecurityEvent> Events { get; } = [];
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
        public Guid ActorId(UserRole role) => role == UserRole.SuperAdmin ? _adminId : _coordinationId;
        public Dictionary<string, string?> States { get; } = new();
        public Dictionary<string, StudentProfile> Profiles { get; } = new();
        public StudentOwner? Owner { get; set; } = new("owner-a", "Coordinación", "coord@example.test");
        public List<string> OwnerLookupEmails { get; } = [];
        public int RepositoryReads { get; private set; }
        public int ProfileReads;
        public int DirectoryReads;
        public bool FailReads { get; set; }

        public Task<IReadOnlyList<StudentReference>> ListAsync(CancellationToken cancellationToken)
        {
            RepositoryReads++;
            return Task.FromResult(items);
        }

        public Task<StudentReference?> FindAsync(Guid id, CancellationToken cancellationToken)
        {
            FindReads++;
            return Task.FromResult(items.SingleOrDefault(item => item.Id == id));
        }

        public Task<string?> ReadStateAsync(string id, CancellationToken cancellationToken)
        {
            StateReads++;
            return FailReads ? throw new InvalidOperationException("error simulado") : Task.FromResult(States.GetValueOrDefault(id));
        }

        public Task<StudentProfile> ReadAsync(string deal, string contact, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref ProfileReads);
            if (FailReads) throw new InvalidOperationException("error simulado");
            return Task.FromResult(Profiles.GetValueOrDefault(deal) ?? Profile("Nombre", "Apellido", "Coordinación", "owner-a"));
        }

        public Task<StudentProfile> ReadDirectoryAsync(string deal, string contact, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref DirectoryReads);
            return ReadAsync(deal, contact, cancellationToken);
        }

        public Task<StudentOwner?> FindByEmailAsync(string email, CancellationToken cancellationToken)
        {
            OwnerLookupEmails.Add(email);
            return Task.FromResult(Owner);
        }

        public Task<UserAccount?> FindByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            if (id != _adminId && id != _coordinationId) return Task.FromResult<UserAccount?>(null);
            return Task.FromResult<UserAccount?>(new UserAccount
            {
                Id = id, Email = SessionEmail,
                Role = id == _adminId ? UserRole.SuperAdmin : UserRole.Coordination,
                Status = ActorStatus, PasswordHash = "synthetic-hash", CreatedAtUtc = UtcNow
            });
        }
        Task<UserAccount?> IUserAccountRepository.FindByEmailAsync(string email, CancellationToken cancellationToken) => throw new NotSupportedException();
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

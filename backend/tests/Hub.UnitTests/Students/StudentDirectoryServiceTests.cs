using Hub.Business.Students;
using Hub.Models.Enums;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentDirectoryServiceTests
{
    [Theory]
    [InlineData(UserRole.SuperAdmin)]
    [InlineData(UserRole.Coordination)]
    public async Task BothRolesCanReadAnyStudentAndFilterByState(UserRole role)
    {
        var active = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var graduated = new StudentReference(Guid.NewGuid(), "deal-b", "contact-b");
        var data = new FakeData([active, graduated]);
        data.States["deal-a"] = "Activo";
        data.States["deal-b"] = "Egresado";
        var service = new StudentDirectoryService(data, data, data);

        var result = await service.ListAsync(role, "Activo", 1, default);

        var student = Assert.Single(result.Items);
        Assert.Equal(active.Id, student.Id);
        Assert.Equal("Nombre", student.Name);
        Assert.Equal("Coordinación", student.Coordination);
        Assert.Equal(1, result.Total);
        Assert.Equal(1, data.ProfileReads);
        Assert.NotNull(await service.GetAsync(role, graduated.Id, default));
    }

    [Fact]
    public async Task UnknownRoleIsRejectedBeforeReadingRecords()
    {
        var data = new FakeData([]);
        var service = new StudentDirectoryService(data, data, data);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListAsync((UserRole)99, "Activo", 1, default));
        Assert.Equal(0, data.RepositoryReads);
    }

    [Fact]
    public async Task OutOfPipelineOrArchivedStudentsDoNotAppearOrOpen()
    {
        var student = new StudentReference(Guid.NewGuid(), "deal-a", "contact-a");
        var data = new FakeData([student]);
        data.States["deal-a"] = null;
        var service = new StudentDirectoryService(data, data, data);
        Assert.Empty((await service.ListAsync(UserRole.Coordination, "Activo", 1, default)).Items);
        Assert.Null(await service.GetAsync(UserRole.SuperAdmin, student.Id, default));
        Assert.Equal(0, data.ProfileReads);
    }

    [Fact]
    public async Task PaginationReadsOnlyTheProfilesOnTheRequestedPage()
    {
        var references = Enumerable.Range(0, 23).Select(i => new StudentReference(Guid.NewGuid(), $"deal-{i}", $"contact-{i}")).ToArray();
        var data = new FakeData(references);
        foreach (var reference in references) data.States[reference.HubspotDealId] = "Activo";
        var result = await new StudentDirectoryService(data, data, data).ListAsync(UserRole.SuperAdmin, "Activo", 2, default);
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
        var service = new StudentDirectoryService(data, data, data);
        await Assert.ThrowsAsync<ArgumentException>(() => service.ListAsync(UserRole.SuperAdmin, "otro", 1, default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ListAsync(UserRole.SuperAdmin, "Activo", 1, default));
    }

    private sealed class FakeData(IReadOnlyList<StudentReference> items) : IStudentDirectoryRepository, IStudentStateReader, IStudentProfileReader
    {
        public Dictionary<string, string?> States { get; } = new();
        public int RepositoryReads { get; private set; }
        public int ProfileReads;
        public bool FailReads { get; init; }
        public Task<IReadOnlyList<StudentReference>> ListAsync(CancellationToken cancellationToken)
        {
            RepositoryReads++;
            return Task.FromResult(items);
        }
        public Task<StudentReference?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(items.SingleOrDefault(item => item.Id == id));
        public Task<string?> ReadStateAsync(string id, CancellationToken cancellationToken) =>
            FailReads ? throw new InvalidOperationException("error simulado") : Task.FromResult(States.GetValueOrDefault(id));
        public Task<StudentProfile> ReadAsync(string deal, string contact, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref ProfileReads);
            return Task.FromResult(new StudentProfile("Nombre", "identidad sintética", "Especialidad", null, true, "Coordinación"));
        }
    }
}

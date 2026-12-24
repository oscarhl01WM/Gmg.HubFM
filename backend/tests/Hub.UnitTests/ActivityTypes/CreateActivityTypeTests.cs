using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using System.Text.Json;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class CreateActivityTypeTests
{
    [Theory]
    [InlineData("PROGRAMA")]
    [InlineData("Programa")]
    public async Task CreationReadsMetadataAgainAndKeepsCanonicalNameWithoutMainOptions(string lookupName)
    {
        var reader = new FakeReader(new(PropertyLookupStatus.Found,
            new("programa", "Programa", "select", [new("a", "Opción", true)])));
        var repository = new FakeRepository();
        var service = new CreateActivityTypeService(reader, repository);

        var search = await service.FindPropertyAsync(lookupName, default);
        var result = await service.CreateAsync(new() { InternalName = lookupName }, default);

        Assert.Equal(PropertyLookupStatus.Found, search.Status);
        Assert.Equal(ActivityTypeCreateStatus.Created, result.Status);
        Assert.Equal(2, reader.Calls);
        Assert.Equal("programa", result.ActivityType!.InternalName);
        Assert.Equal("[]", result.ActivityType.SpecialProperties);
        Assert.Same(result.ActivityType, repository.Saved);
        Assert.Empty(repository.Reservations!);
    }

    [Theory]
    [InlineData(PropertyLookupStatus.NotFound, ActivityTypeCreateStatus.NotFound)]
    [InlineData(PropertyLookupStatus.Unsupported, ActivityTypeCreateStatus.Unsupported)]
    [InlineData(PropertyLookupStatus.InvalidResponse, ActivityTypeCreateStatus.InvalidResponse)]
    [InlineData(PropertyLookupStatus.Unavailable, ActivityTypeCreateStatus.Unavailable)]
    public async Task FailedLookupDoesNotSave(PropertyLookupStatus status, ActivityTypeCreateStatus expected)
    {
        var repository = new FakeRepository();
        var service = new CreateActivityTypeService(new FakeReader(new(status, null)), repository);

        var result = await service.CreateAsync(new() { InternalName = "programa" }, default);

        Assert.Equal(expected, result.Status);
        Assert.Null(repository.Saved);
    }

    [Theory]
    [InlineData(ActivityTypeWriteResult.DuplicateType, ActivityTypeCreateStatus.DuplicateType)]
    [InlineData(ActivityTypeWriteResult.DuplicateRemoteProperty, ActivityTypeCreateStatus.DuplicateRemoteProperty)]
    [InlineData(ActivityTypeWriteResult.VersionConflict, ActivityTypeCreateStatus.Conflict)]
    public async Task StorageConflictsBecomeSafeResults(ActivityTypeWriteResult conflict, ActivityTypeCreateStatus expected)
    {
        var repository = new FakeRepository { WriteResult = conflict };
        var service = new CreateActivityTypeService(new FakeReader(new(PropertyLookupStatus.Found,
            new("programa", "Programa", "text", null))), repository);

        var result = await service.CreateAsync(new() { InternalName = "programa" }, default);

        Assert.Equal(expected, result.Status);
        Assert.Null(result.ActivityType);
    }

    [Fact]
    public async Task UnsupportedMetadataDoesNotSave()
    {
        var repository = new FakeRepository();
        var service = new CreateActivityTypeService(new FakeReader(new(PropertyLookupStatus.Found,
            new("propiedad", "Propiedad", "number", null))), repository);
        var result = await service.CreateAsync(new() { InternalName = "propiedad" }, default);
        Assert.Equal(ActivityTypeCreateStatus.Unsupported, result.Status);
        Assert.Null(repository.Saved);
    }

    [Fact]
    public async Task MissingMetadataIsNotTreatedAsFound()
    {
        var service = new CreateActivityTypeService(new FakeReader(new(PropertyLookupStatus.Found, null)), new FakeRepository());
        Assert.Equal(PropertyLookupStatus.InvalidResponse, (await service.FindPropertyAsync("propiedad", default)).Status);
    }

    [Theory]
    [InlineData("", "Nombre")]
    [InlineData("propiedad", " ")]
    public async Task MetadataWithoutNameOrInternalNameIsRejected(string internalName, string name)
    {
        var service = new CreateActivityTypeService(new FakeReader(new(PropertyLookupStatus.Found,
            new(internalName, name, "text", null))), new FakeRepository());
        Assert.Equal(PropertyLookupStatus.InvalidResponse, (await service.FindPropertyAsync("propiedad", default)).Status);
    }

    [Fact]
    public async Task MetadataThatCannotFitTheUniqueKeyIsRejectedBeforeSaving()
    {
        var repository = new FakeRepository();
        var service = new CreateActivityTypeService(new FakeReader(new(PropertyLookupStatus.Found,
            new("propiedad", new string('a', 451), "text", null))), repository);

        var result = await service.CreateAsync(new() { InternalName = "propiedad" }, default);

        Assert.Equal(ActivityTypeCreateStatus.InvalidResponse, result.Status);
        Assert.Null(repository.Saved);
    }

    [Fact]
    public async Task NullRequestIsRejected()
    {
        var service = new CreateActivityTypeService(new FakeReader(new(PropertyLookupStatus.NotFound, null)), new FakeRepository());
        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CreateAsync(null!, default));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankSearchDoesNotCallProvider(string? value)
    {
        var reader = new FakeReader(new(PropertyLookupStatus.NotFound, null));
        var result = await new CreateActivityTypeService(reader, new FakeRepository()).FindPropertyAsync(value, default);
        Assert.Equal(PropertyLookupStatus.InvalidInput, result.Status);
        Assert.Equal(0, reader.Calls);
    }

    [Fact]
    public async Task InvalidSpecialPropertiesCannotBeSilentlyDiscarded()
    {
        var reader = new FakeReader(new(PropertyLookupStatus.Found, new("name", "Nombre", "text", null)));
        var repo = new FakeRepository();
        var request = new CreateActivityTypeRequest { InternalName = "name", SpecialProperties = [new() { IsLocal = true, Name = "Observación", IsRequiredForCompletion = false }] };
        var result = await new CreateActivityTypeService(reader, repo).CreateAsync(request, default);
        Assert.Equal(ActivityTypeCreateStatus.InvalidInput, result.Status);
        Assert.Equal(0, reader.Calls);
        Assert.Null(repo.Saved);
    }

    [Fact]
    public async Task LocalSpecialPropertiesAreSavedWithExplicitCompletionRequirements()
    {
        var reader = new FakeReader(new(PropertyLookupStatus.Found, new("name", "Nombre", "text", null)));
        var repo = new FakeRepository();
        var request = new CreateActivityTypeRequest { InternalName = "name", SpecialProperties = [
            new() { IsLocal = true, Name = "Observación", PropertyType = "textarea", IsRequiredForCompletion = false },
            new() { IsLocal = true, Name = "Comentario", PropertyType = "text", IsRequiredForCompletion = true }
        ] };

        var result = await new CreateActivityTypeService(reader, repo).CreateAsync(request, default);

        Assert.Equal(ActivityTypeCreateStatus.Created, result.Status);
        using var document = JsonDocument.Parse(result.ActivityType!.SpecialProperties);
        var properties = document.RootElement;
        Assert.Equal(2, properties.GetArrayLength());
        Assert.False(properties[0].GetProperty("isRequiredForCompletion").GetBoolean());
        Assert.True(properties[1].GetProperty("isRequiredForCompletion").GetBoolean());
        Assert.True(properties[0].GetProperty("isLocal").GetBoolean());
        Assert.Equal(JsonValueKind.Null, properties[0].GetProperty("internalName").ValueKind);
        Assert.Empty(repo.Reservations!);
    }

    [Fact]
    public async Task LocalPropertyWithoutCompletionChoiceDoesNotCallProviderOrSave()
    {
        var reader = new FakeReader(new(PropertyLookupStatus.Found, new("name", "Nombre", "text", null)));
        var repo = new FakeRepository();
        var request = new CreateActivityTypeRequest { InternalName = "name", SpecialProperties = [
            new() { IsLocal = true, Name = "Observación", PropertyType = "text" }
        ] };
        var result = await new CreateActivityTypeService(reader, repo).CreateAsync(request, default);
        Assert.Equal(ActivityTypeCreateStatus.InvalidInput, result.Status);
        Assert.Equal(0, reader.Calls);
        Assert.Null(repo.Saved);
    }

    private sealed class FakeReader(PropertyLookupResult result) : IActivityTypePropertyReader
    {
        public int Calls { get; private set; }
        public Task<PropertyLookupResult> FindAsync(string internalName, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(result);
        }
    }

    private sealed class FakeRepository : IActivityTypeRepository
    {
        public ActivityTypeWriteResult WriteResult { get; init; } = ActivityTypeWriteResult.Saved;
        public ActivityType? Saved { get; private set; }
        public IReadOnlyList<string>? Reservations { get; private set; }
        public Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType, IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken)
        {
            if (WriteResult == ActivityTypeWriteResult.Saved) { Saved = activityType; Reservations = remotePropertyInternalNames; }
            return Task.FromResult(WriteResult);
        }
        public Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

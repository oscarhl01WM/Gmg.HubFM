using System.Text.Json;
using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class RemoteSpecialPropertyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UsesFreshMetadataAndKeepsCompletionChoice(bool required)
    {
        var reader = new Reader();
        var repository = new Repository();
        var request = Request(new CreateSpecialPropertyRequest { IsLocal = false, InternalName = "CURSO", Name = "No confiable",
            PropertyType = "text", IsRequiredForCompletion = required });

        var result = await new CreateActivityTypeService(reader, repository).CreateAsync(request, default);

        Assert.Equal(ActivityTypeCreateStatus.Created, result.Status);
        Assert.Equal(new[] { "principal", "CURSO" }, reader.Names);
        Assert.Equal(new[] { "curso" }, repository.Reservations);
        using var json = JsonDocument.Parse(result.ActivityType!.SpecialProperties);
        var property = json.RootElement[0];
        Assert.Equal("Curso oficial", property.GetProperty("name").GetString());
        Assert.Equal("select", property.GetProperty("propertyType").GetString());
        Assert.Equal("curso", property.GetProperty("internalName").GetString());
        Assert.False(property.GetProperty("isLocal").GetBoolean());
        Assert.Equal(required, property.GetProperty("isRequiredForCompletion").GetBoolean());
        Assert.True(property.GetProperty("options")[0].GetProperty("hidden").GetBoolean());
    }

    [Theory]
    [InlineData("select")]
    [InlineData("multiSelect")]
    [InlineData("text")]
    [InlineData("textarea")]
    [InlineData("phoneNumber")]
    public async Task SavesEachSupportedRemoteType(string type)
    {
        var repository = new Repository();
        var result = await new CreateActivityTypeService(new Reader { RemoteType = type }, repository).CreateAsync(
            Request(new CreateSpecialPropertyRequest { IsLocal = false, InternalName = "curso", IsRequiredForCompletion = false }), default);
        Assert.Equal(ActivityTypeCreateStatus.Created, result.Status);
        using var json = JsonDocument.Parse(result.ActivityType!.SpecialProperties);
        Assert.Equal(type, json.RootElement[0].GetProperty("propertyType").GetString());
    }

    [Theory]
    [InlineData(PropertyLookupStatus.NotFound, ActivityTypeCreateStatus.NotFound)]
    [InlineData(PropertyLookupStatus.Unsupported, ActivityTypeCreateStatus.Unsupported)]
    [InlineData(PropertyLookupStatus.Unavailable, ActivityTypeCreateStatus.Unavailable)]
    [InlineData(PropertyLookupStatus.InvalidResponse, ActivityTypeCreateStatus.InvalidResponse)]
    public async Task RemoteLookupFailureNeverSaves(PropertyLookupStatus remoteStatus, ActivityTypeCreateStatus expected)
    {
        var reader = new Reader { RemoteStatus = remoteStatus };
        var repository = new Repository();
        var result = await new CreateActivityTypeService(reader, repository).CreateAsync(
            Request(new CreateSpecialPropertyRequest { IsLocal = false, InternalName = "curso", IsRequiredForCompletion = true }), default);

        Assert.Equal(expected, result.Status);
        Assert.Null(repository.Saved);
    }

    [Fact]
    public async Task RepeatedCanonicalNameIsRejectedBeforeSaving()
    {
        var repository = new Repository();
        var result = await new CreateActivityTypeService(new Reader(), repository).CreateAsync(Request(
            new() { IsLocal = false, InternalName = "curso", IsRequiredForCompletion = true },
            new() { IsLocal = false, InternalName = "CURSO", IsRequiredForCompletion = false }), default);

        Assert.Equal(ActivityTypeCreateStatus.DuplicateRemoteProperty, result.Status);
        Assert.Null(repository.Saved);
    }

    [Fact]
    public async Task SelectionWithoutOptionsIsRejectedWithoutSaving()
    {
        var repository = new Repository();
        var result = await new CreateActivityTypeService(new Reader { MissingOptions = true }, repository).CreateAsync(
            Request(new CreateSpecialPropertyRequest { IsLocal = false, InternalName = "curso", IsRequiredForCompletion = false }), default);

        Assert.Equal(ActivityTypeCreateStatus.InvalidResponse, result.Status);
        Assert.Null(repository.Saved);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("curso", null)]
    public async Task MissingRemoteConfigurationIsRejectedBeforeReading(string? name, bool? required)
    {
        var reader = new Reader();
        var repository = new Repository();
        var result = await new CreateActivityTypeService(reader, repository).CreateAsync(
            Request(new CreateSpecialPropertyRequest { IsLocal = false, InternalName = name, IsRequiredForCompletion = required }), default);

        Assert.Equal(ActivityTypeCreateStatus.InvalidInput, result.Status);
        Assert.Empty(reader.Names);
        Assert.Null(repository.Saved);
    }

    private static CreateActivityTypeRequest Request(params CreateSpecialPropertyRequest[] properties) =>
        new() { InternalName = "principal", SpecialProperties = properties };

    private sealed class Reader : IActivityTypePropertyReader
    {
        public List<string> Names { get; } = [];
        public PropertyLookupStatus RemoteStatus { get; init; } = PropertyLookupStatus.Found;
        public bool MissingOptions { get; init; }
        public string RemoteType { get; init; } = "select";

        public Task<PropertyLookupResult> FindAsync(string internalName, CancellationToken cancellationToken)
        {
            Names.Add(internalName);
            if (internalName == "principal")
                return Task.FromResult(new PropertyLookupResult(PropertyLookupStatus.Found, new("principal", "Principal", "text", null)));
            return Task.FromResult(RemoteStatus == PropertyLookupStatus.Found
                ? new PropertyLookupResult(RemoteStatus, new("curso", "Curso oficial", RemoteType,
                    RemoteType is "select" or "multiSelect" && !MissingOptions ? [new("a", "Anterior", true)] : null))
                : new PropertyLookupResult(RemoteStatus, null));
        }
    }

    private sealed class Repository : IActivityTypeRepository
    {
        public ActivityType? Saved { get; private set; }
        public IReadOnlyList<string>? Reservations { get; private set; }
        public Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType, IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken)
        {
            Saved = activityType;
            Reservations = remotePropertyInternalNames;
            return Task.FromResult(ActivityTypeWriteResult.Saved);
        }
        public Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

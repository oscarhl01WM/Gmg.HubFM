using System.Text.Json;
using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class SpecialPropertyTests
{
    [Theory]
    [InlineData("text", true)]
    [InlineData("textarea", false)]
    public async Task LocalPropertiesKeepTypeAndCompletionChoiceWithoutRemoteName(string type, bool required)
    {
        var repository = new FakeRepository();
        var service = new CreateActivityTypeService(new FakeReader(), repository);
        var result = await service.CreateAsync(new CreateActivityTypeRequest
        {
            InternalName = "principal",
            SpecialProperties = [new() { IsLocal = true, Name = "Anotaciones", PropertyType = type, IsRequiredForCompletion = required }]
        }, default);

        Assert.Equal(ActivityTypeCreateStatus.Created, result.Status);
        using var json = JsonDocument.Parse(result.ActivityType!.SpecialProperties);
        var property = json.RootElement[0];
        Assert.Equal(type, property.GetProperty("propertyType").GetString());
        Assert.Equal(required, property.GetProperty("isRequiredForCompletion").GetBoolean());
        Assert.Equal(JsonValueKind.Null, property.GetProperty("internalName").ValueKind);
        Assert.NotEqual(Guid.Empty, property.GetProperty("id").GetGuid());
        Assert.Empty(repository.Reservations!);
    }

    [Theory]
    [InlineData(null, "text", true, true)]
    [InlineData(" ", "text", true, true)]
    [InlineData("Nota", "number", true, true)]
    [InlineData("Nota", "text", null, true)]
    [InlineData("Nota", "text", true, null)]
    public async Task InvalidLocalConfigurationIsRejectedBeforeAnyExternalRead(
        string? name, string? type, bool? required, bool? isLocal)
    {
        var reader = new FakeReader();
        var repository = new FakeRepository();
        var service = new CreateActivityTypeService(reader, repository);
        var result = await service.CreateAsync(new CreateActivityTypeRequest
        {
            InternalName = "principal",
            SpecialProperties = [new() { IsLocal = isLocal, Name = name, PropertyType = type, IsRequiredForCompletion = required }]
        }, default);

        Assert.Equal(ActivityTypeCreateStatus.InvalidInput, result.Status);
        Assert.Equal(0, reader.Calls);
        Assert.Equal(0, repository.Writes);
    }

    [Fact]
    public async Task MultipleLocalPropertiesReceiveDistinctStableIdentifiers()
    {
        var repository = new FakeRepository();
        var service = new CreateActivityTypeService(new FakeReader(), repository);
        var result = await service.CreateAsync(new CreateActivityTypeRequest
        {
            InternalName = "principal",
            SpecialProperties = [
                new() { IsLocal = true, Name = "Uno", PropertyType = "text", IsRequiredForCompletion = false },
                new() { IsLocal = true, Name = "Dos", PropertyType = "text", IsRequiredForCompletion = true }
            ]
        }, default);

        using var firstRead = JsonDocument.Parse(result.ActivityType!.SpecialProperties);
        using var secondRead = JsonDocument.Parse(repository.Saved!.SpecialProperties);
        var firstId = firstRead.RootElement[0].GetProperty("id").GetGuid();
        Assert.NotEqual(firstId, firstRead.RootElement[1].GetProperty("id").GetGuid());
        Assert.Equal(firstId, secondRead.RootElement[0].GetProperty("id").GetGuid());
    }

    private sealed class FakeReader : IActivityTypePropertyReader
    {
        public int Calls { get; private set; }
        public Task<PropertyLookupResult> FindAsync(string internalName, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new PropertyLookupResult(PropertyLookupStatus.Found,
                new("principal", "Principal", "text", null)));
        }
    }

    private sealed class FakeRepository : IActivityTypeRepository
    {
        public int Writes { get; private set; }
        public ActivityType? Saved { get; private set; }
        public IReadOnlyList<string>? Reservations { get; private set; }
        public Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType, IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken)
        {
            Writes++;
            Saved = activityType;
            Reservations = remotePropertyInternalNames;
            return Task.FromResult(ActivityTypeWriteResult.Saved);
        }
        public Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

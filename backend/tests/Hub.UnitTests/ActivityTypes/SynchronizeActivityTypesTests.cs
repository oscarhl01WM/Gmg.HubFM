using System.Text.Json;
using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class SynchronizeActivityTypesTests
{
    [Fact]
    public async Task EmptyCatalogHasExplicitEmptyResult()
    {
        var result = await new SynchronizeActivityTypesService(new Reader(), new Repository()).SynchronizeAsync(default);
        Assert.Equal("empty", result.Status);
        Assert.Equal(0, result.Total);
    }

    [Fact]
    public async Task UpdatesOptionsWithoutLosingRequirementOrFutureFieldsAndIsIdempotent()
    {
        var type = CreateType();
        var repository = new Repository(type);
        var service = new SynchronizeActivityTypesService(new Reader(), repository);
        var first = await service.SynchronizeAsync(default);
        var second = await service.SynchronizeAsync(default);

        Assert.Equal("completed", first.Status);
        Assert.Equal(2, first.Total);
        Assert.Equal(2, first.Updated);
        Assert.Equal(2, second.Unchanged);
        using var document = JsonDocument.Parse(repository.Item!.SpecialProperties);
        var property = document.RootElement[0];
        Assert.True(property.GetProperty("isRequiredForCompletion").GetBoolean());
        Assert.Equal("conservar", property.GetProperty("futuro").GetString());
        var options = property.GetProperty("options");
        Assert.True(options[0].GetProperty("hidden").GetBoolean());
        Assert.False(options[1].GetProperty("hidden").GetBoolean());
        Assert.Equal("Nueva", options[1].GetProperty("label").GetString());
    }

    [Fact]
    public async Task FailureOnOneReferenceDoesNotPreventAnotherUpdate()
    {
        var repository = new Repository(CreateType());
        var result = await new SynchronizeActivityTypesService(new Reader { FailSpecial = true }, repository).SynchronizeAsync(default);
        Assert.Equal("partial", result.Status);
        Assert.Equal(1, result.Updated);
        Assert.Equal(1, result.Failed);
        Assert.Equal("especial", Assert.Single(result.Errors).InternalName);
        using var document = JsonDocument.Parse(repository.Item!.SpecialProperties);
        Assert.False(document.RootElement[0].GetProperty("options")[0].GetProperty("hidden").GetBoolean());
    }

    [Fact]
    public async Task ChangedTypeIsRejectedWithoutModifyingSpecialProperty()
    {
        var repository = new Repository(CreateType());
        var result = await new SynchronizeActivityTypesService(new Reader { ChangeSpecialType = true }, repository).SynchronizeAsync(default);
        Assert.Equal("partial", result.Status);
        Assert.Equal("type_changed", Assert.Single(result.Errors).Code);
        using var document = JsonDocument.Parse(repository.Item!.SpecialProperties);
        Assert.Equal("Nombre anterior", document.RootElement[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task RetriesConcurrentVersionConflictBeforeSaving()
    {
        var repository = new Repository(CreateType()) { Conflicts = 1 };
        var result = await new SynchronizeActivityTypesService(new Reader(), repository).SynchronizeAsync(default);
        Assert.Equal("completed", result.Status);
        Assert.Equal(3, repository.UpdateCalls);
    }

    [Fact]
    public async Task ExhaustedConflictsAreReportedWithoutOverwritingSavedConfiguration()
    {
        var repository = new Repository(CreateType()) { Conflicts = 10 };
        var result = await new SynchronizeActivityTypesService(new Reader(), repository).SynchronizeAsync(default);
        Assert.Equal("failed", result.Status);
        Assert.Equal(2, result.Failed);
        Assert.All(result.Errors, error => Assert.Equal("conflict", error.Code));
        Assert.Equal("Nombre inicial", repository.Item!.Name);
        Assert.Equal(6, repository.UpdateCalls);
    }

    [Fact]
    public async Task ConflictingVisibleNameIsReportedWithoutPreventingSpecialUpdate()
    {
        var repository = new Repository(CreateType()) { DuplicateNext = true };
        var result = await new SynchronizeActivityTypesService(new Reader(), repository).SynchronizeAsync(default);
        Assert.Equal("partial", result.Status);
        Assert.Equal("duplicate_type", Assert.Single(result.Errors).Code);
        Assert.Equal("Nombre inicial", repository.Item!.Name);
        Assert.Equal(1, result.Updated);
    }

    [Fact]
    public async Task ReappearingOptionCopiesProviderHiddenAndPreservesAdditionalData()
    {
        var type = CreateType();
        type.UpdateSpecialProperties(type.SpecialProperties.Replace("\"hidden\":false", "\"hidden\":true,\"detalleFuturo\":\"conservar\""));
        var repository = new Repository(type);
        var result = await new SynchronizeActivityTypesService(new Reader { ReturnPrevious = true }, repository).SynchronizeAsync(default);
        Assert.Equal("completed", result.Status);
        using var document = JsonDocument.Parse(repository.Item!.SpecialProperties);
        var option = document.RootElement[0].GetProperty("options")[0];
        Assert.False(option.GetProperty("hidden").GetBoolean());
        Assert.Equal("Renombrada", option.GetProperty("label").GetString());
        Assert.Equal("conservar", option.GetProperty("detalleFuturo").GetString());
    }

    private static ActivityType CreateType()
    {
        var type = new ActivityType(Guid.NewGuid(), "Nombre inicial", "principal", "text");
        var id = Guid.NewGuid();
        type.UpdateSpecialProperties($$"""[{"id":"{{id}}","name":"Nombre anterior","propertyType":"select","isLocal":false,"isRequiredForCompletion":true,"internalName":"especial","futuro":"conservar","options":[{"value":"antigua","label":"Anterior","hidden":false}]}]""");
        return type;
    }

    private sealed class Reader : IActivityTypePropertyReader
    {
        public bool FailSpecial { get; init; }
        public bool ChangeSpecialType { get; init; }
        public bool ReturnPrevious { get; init; }
        public Task<PropertyLookupResult> FindAsync(string name, CancellationToken cancellationToken)
        {
            if (name == "principal") return Task.FromResult(new PropertyLookupResult(PropertyLookupStatus.Found, new(name, "Nombre actualizado", "text", null)));
            if (FailSpecial) return Task.FromResult(new PropertyLookupResult(PropertyLookupStatus.Unavailable, null));
            return Task.FromResult(new PropertyLookupResult(PropertyLookupStatus.Found,
                new(name, "Nombre nuevo", ChangeSpecialType ? "text" : "select", ReturnPrevious
                    ? [new("antigua", "Renombrada", false)] : [new("nueva", "Nueva", false)])));
        }
    }

    private sealed class Repository(ActivityType? item = null) : IActivityTypeRepository
    {
        public ActivityType? Item { get; private set; } = item;
        public int Conflicts { get; set; }
        public bool DuplicateNext { get; set; }
        public int UpdateCalls { get; private set; }
        public Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ActivityType>>(Item is null ? [] : [Copy(Item)]);
        public Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(Item?.Id == id ? Copy(Item) : null);
        public Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType, IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion, CancellationToken cancellationToken)
        {
            UpdateCalls++;
            if (DuplicateNext) { DuplicateNext = false; return Task.FromResult(ActivityTypeWriteResult.DuplicateType); }
            if (Conflicts > 0) { Conflicts--; return Task.FromResult(ActivityTypeWriteResult.VersionConflict); }
            Item = Copy(activityType);
            return Task.FromResult(ActivityTypeWriteResult.Saved);
        }
        private static ActivityType Copy(ActivityType source)
        {
            var copy = new ActivityType(source.Id, source.Name, source.InternalName, source.PropertyType);
            copy.UpdateSpecialProperties(source.SpecialProperties);
            return copy;
        }
    }
}

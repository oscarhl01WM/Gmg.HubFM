using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using System.Text.Json;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypeQueryServiceTests
{
    [Fact]
    public async Task ListReturnsOnlyCatalogFields()
    {
        var first = new ActivityType(Guid.NewGuid(), "Programa", "programa", "select");
        var service = new ActivityTypeQueryService(new FakeRepository([first]));

        var result = await service.ListAsync(default);

        var item = Assert.Single(result);
        Assert.Equal(first.Id, item.Id);
        Assert.Equal("Programa", item.Name);
        Assert.Equal("programa", item.InternalName);
        Assert.Equal("select", item.PropertyType);
    }

    [Fact]
    public async Task ListHandlesEmptyCatalog()
    {
        var service = new ActivityTypeQueryService(new FakeRepository([]));
        Assert.Empty(await service.ListAsync(default));
    }

    [Fact]
    public async Task FindReturnsNullForMissingType()
    {
        var service = new ActivityTypeQueryService(new FakeRepository([]));
        Assert.Null(await service.FindAsync(Guid.NewGuid(), default));
    }

    [Fact]
    public async Task DetailReturnsSpecialPropertiesAndPreservesCompletionAndOptionState()
    {
        var localId = Guid.NewGuid();
        var remoteId = Guid.NewGuid();
        var item = new ActivityType(Guid.NewGuid(), "Programa", "programa", "text", [
            new(localId, "Observaciones", "textarea", true, false, null, null),
            new(remoteId, "Centro", "select", false, true, "centro", [new("a", "Centro A", true)])
        ]);
        var result = await new ActivityTypeQueryService(new FakeRepository([item])).FindAsync(item.Id, default);

        Assert.NotNull(result);
        Assert.Equal(2, result.SpecialProperties.Count);
        Assert.Equal(localId, result.SpecialProperties[0].Id);
        Assert.False(result.SpecialProperties[0].IsRequiredForCompletion);
        Assert.Null(result.SpecialProperties[0].InternalName);
        Assert.Equal(remoteId, result.SpecialProperties[1].Id);
        Assert.True(result.SpecialProperties[1].IsRequiredForCompletion);
        var option = Assert.Single(result.SpecialProperties[1].Options!);
        Assert.Equal("a", option.Value);
        Assert.True(option.Hidden);
        using var response = JsonDocument.Parse(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        var serializedOption = response.RootElement.GetProperty("specialProperties")[1].GetProperty("options")[0];
        Assert.True(serializedOption.GetProperty("hidden").GetBoolean());
        Assert.False(serializedOption.TryGetProperty("isActive", out _));
    }

    [Fact]
    public async Task InvalidStoredPropertyIsNotExposedAsValidConfiguration()
    {
        var item = new ActivityType(Guid.NewGuid(), "Programa", "programa", "text", [
            new(Guid.Empty, "Observaciones", "text", true, false, null, null)
        ]);
        var service = new ActivityTypeQueryService(new FakeRepository([item]));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.FindAsync(item.Id, default));
    }

    [Fact]
    public async Task RemoteSelectionWithoutOptionsIsRejected()
    {
        var item = new ActivityType(Guid.NewGuid(), "Programa", "programa", "text", [
            new(Guid.NewGuid(), "Centro", "select", false, true, "centro", null)
        ]);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ActivityTypeQueryService(new FakeRepository([item])).FindAsync(item.Id, default));
    }

    [Fact]
    public async Task DuplicateOptionValuesAreRejectedInsteadOfBeingMisrepresented()
    {
        var item = new ActivityType(Guid.NewGuid(), "Programa", "programa", "text", [
            new(Guid.NewGuid(), "Centro", "select", false, true, "centro", [new("a", "A", true), new("a", "Otro", false)])
        ]);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ActivityTypeQueryService(new FakeRepository([item])).FindAsync(item.Id, default));
    }

    [Fact]
    public async Task LocalPropertyWithUnsupportedTypeIsRejected()
    {
        var item = new ActivityType(Guid.NewGuid(), "Programa", "programa", "text", [
            new(Guid.NewGuid(), "Centro", "select", true, true, null, null)
        ]);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ActivityTypeQueryService(new FakeRepository([item])).FindAsync(item.Id, default));
    }

    private sealed class FakeRepository(IReadOnlyList<ActivityType> items) : IActivityTypeRepository
    {
        public Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken) => Task.FromResult(items);
        public Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(items.FirstOrDefault(item => item.Id == id));
        public Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType, IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

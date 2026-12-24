using System.Text.Json;
using Hub.Models.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class SpecialPropertyModelTests
{
    [Fact]
    public void SerializationPreservesOptionalFlagAndRemoteOptionIdentity()
    {
        var property = new SpecialProperty(Guid.NewGuid(), "Centro", "select", false, false,
            "centro", [new ActivityOption("a", "Centro A", true)]);

        var json = JsonSerializer.Serialize(property);
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.False(root.GetProperty("isRequiredForCompletion").GetBoolean());
        Assert.False(root.GetProperty("isLocal").GetBoolean());
        Assert.Equal("centro", root.GetProperty("internalName").GetString());
        Assert.Equal("a", root.GetProperty("options")[0].GetProperty("value").GetString());
        Assert.True(root.GetProperty("options")[0].GetProperty("hidden").GetBoolean());
        Assert.False(root.GetProperty("options")[0].TryGetProperty("isActive", out _));
        var restored = JsonSerializer.Deserialize<SpecialProperty>(json)!;
        Assert.Equal(property.Id, restored.Id);
        Assert.False(restored.IsRequiredForCompletion);
        Assert.Equal("a", Assert.Single(restored.Options!).Value);
    }
}

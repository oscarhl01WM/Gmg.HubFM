using Hub.Models.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypeNameTests
{
    [Theory]
    [InlineData(" Inglés ", "inglés")]
    [InlineData("  PROGRAMA_INGLES  ", "programa_ingles")]
    [InlineData("Ñandú", "ñANDÚ")]
    public void NamesIgnoreCaseAndOuterWhitespace(string first, string second)
    {
        Assert.Equal(ActivityType.NormalizeName(first), ActivityType.NormalizeName(second));
    }

    [Theory]
    [InlineData("ingles", "inglés")]
    [InlineData("a b", "ab")]
    [InlineData("café", "cafe\u0301")]
    public void NamesPreserveAccentsInternalSpacesAndUnicodeRepresentation(string first, string second)
    {
        Assert.NotEqual(ActivityType.NormalizeName(first), ActivityType.NormalizeName(second));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyNameIsRejected(string? value)
    {
        Assert.ThrowsAny<ArgumentException>(() => ActivityType.NormalizeName(value!));
    }

    [Fact]
    public void CreationKeepsOriginalNamesAndDerivesIndependentKeys()
    {
        var item = new ActivityType(Guid.NewGuid(), " Inglés ", " programa_ingles ", "select");

        Assert.Equal(" Inglés ", item.Name);
        Assert.Equal(" programa_ingles ", item.InternalName);
        Assert.Equal(ActivityType.NormalizeName("Inglés"), item.NormalizedName);
        Assert.Equal(ActivityType.NormalizeName("programa_ingles"), item.NormalizedInternalName);
        Assert.Equal("[]", item.SpecialProperties);
    }

    [Theory]
    [InlineData("number")]
    [InlineData("")]
    public void UnsupportedPropertyTypeIsRejected(string propertyType)
    {
        Assert.Throws<ArgumentException>(() => new ActivityType(Guid.NewGuid(), "Nombre", "name", propertyType));
    }

    [Fact]
    public void EmptyIdentifierIsRejected()
    {
        Assert.Throws<ArgumentException>(() => new ActivityType(Guid.Empty, "Nombre", "name", "text"));
    }

    [Fact]
    public void ComparisonKeyFitsTheDatabaseIndex()
    {
        Assert.Equal(450, ActivityType.NormalizeName(new string('a', 450)).Length);
        Assert.Throws<ArgumentException>(() => ActivityType.NormalizeName(new string('a', 451)));
    }
}

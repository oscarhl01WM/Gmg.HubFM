using Hub.Models.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class StudentIdentityTests
{
    [Theory]
    [InlineData(null, "contact")]
    [InlineData("", "contact")]
    [InlineData(" ", "contact")]
    [InlineData("deal", null)]
    [InlineData("deal", "")]
    [InlineData("deal", " ")]
    public void Constructor_RejectsMissingIds(string? dealId, string? contactId)
    {
        Assert.ThrowsAny<ArgumentException>(() => new StudentIdentity(dealId!, contactId!));
    }

    [Fact]
    public void Constructor_PreservesOpaqueIds()
    {
        var identity = new StudentIdentity("deal:001-A", "contact:0001-B");

        Assert.Equal("deal:001-A", identity.HubspotDealId);
        Assert.Equal("contact:0001-B", identity.HubspotContactId);
    }

    [Fact]
    public void MultipleDealsCanReferenceSameContact()
    {
        var first = new StudentIdentity("deal-one", "contact-one");
        var second = new StudentIdentity("deal-two", "contact-one");

        Assert.Equal(first.HubspotContactId, second.HubspotContactId);
        Assert.NotEqual(first.HubspotDealId, second.HubspotDealId);
    }
}

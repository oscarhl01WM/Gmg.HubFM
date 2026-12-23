using Hub.Models.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class RemotePropertyReservationTests
{
    [Fact]
    public void KeepsCanonicalNameAndDerivesComparisonKey()
    {
        var activityTypeId = Guid.NewGuid();
        var reservation = new RemotePropertyReservation(activityTypeId, "Campo_Ñ");

        Assert.Equal(activityTypeId, reservation.ActivityTypeId);
        Assert.Equal("Campo_Ñ", reservation.InternalName);
        Assert.Equal(ActivityType.NormalizeName("campo_ñ"), reservation.NormalizedInternalName);
    }

    [Fact]
    public void RejectsEmptyActivityTypeIdentifier() =>
        Assert.Throws<ArgumentException>(() => new RemotePropertyReservation(Guid.Empty, "campo"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void RejectsMissingInternalName(string? internalName) =>
        Assert.ThrowsAny<ArgumentException>(() => new RemotePropertyReservation(Guid.NewGuid(), internalName!));
}

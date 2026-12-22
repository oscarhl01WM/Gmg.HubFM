using Hub.Business.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class CoordinatorPortfolioAuthorizationTests
{
    [Fact]
    public void ActiveCoordinatorWithUniqueMatchingEmail_CanEditOwnPortfolio()
    {
        Assert.True(CoordinatorPortfolioAuthorization.CanEdit("coord@example.test", "COORD@example.test", true, 1));
    }

    [Theory]
    [InlineData(false, "coord@example.test", 1)]
    [InlineData(null, "coord@example.test", 1)]
    [InlineData(true, null, 1)]
    [InlineData(true, "", 1)]
    [InlineData(true, "other@example.test", 1)]
    [InlineData(true, "coord@example.test", 0)]
    [InlineData(true, "coord@example.test", 2)]
    public void InactiveUnknownOrUnmatchedCoordinator_DoesNotGrantOwnPortfolio(
        bool? active, string? coordinatorEmail, int matches)
    {
        Assert.False(CoordinatorPortfolioAuthorization.CanEdit("coord@example.test", coordinatorEmail, active, matches));
    }

    [Fact]
    public void MissingHubUsername_DoesNotGrantOwnPortfolio()
    {
        Assert.False(CoordinatorPortfolioAuthorization.CanEdit(null, "coord@example.test", true, 1));
    }
}

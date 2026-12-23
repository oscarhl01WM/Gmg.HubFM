using Hub.Models.Enums;
using Hub.Models.Identity;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class UserAccountTests
{
    [Fact]
    public void CanEditAcrossPortfolios_DefaultsToFalse()
    {
        var account = CreateAccount(UserAccountStatus.Active, "protected-credential");

        Assert.False(account.CanEditAcrossPortfolios);
    }

    [Theory]
    [InlineData(UserAccountStatus.Deactivated)]
    [InlineData(UserAccountStatus.PendingInitialPassword)]
    [InlineData(UserAccountStatus.PendingReactivation)]
    public void CanSignIn_NonActiveAccount_ReturnsFalse(UserAccountStatus status)
    {
        var account = CreateAccount(status, "protected-credential");

        Assert.False(account.CanSignIn());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void CanSignIn_ActiveAccountWithoutCredential_ReturnsFalse(string? passwordHash)
    {
        var account = CreateAccount(UserAccountStatus.Active, passwordHash);

        Assert.False(account.CanSignIn());
    }

    [Fact]
    public void CanSignIn_ActiveAccountWithCredential_ReturnsTrue()
    {
        var account = CreateAccount(UserAccountStatus.Active, "protected-credential");

        Assert.True(account.CanSignIn());
    }

    private static UserAccount CreateAccount(UserAccountStatus status, string? passwordHash) =>
        new()
        {
            Id = Guid.Parse("a533c5af-69ce-4cf8-9827-8ed807a1df76"),
            Email = "synthetic@example.test",
            Role = UserRole.Coordination,
            Status = status,
            PasswordHash = passwordHash,
            CreatedAtUtc = DateTimeOffset.UnixEpoch,
            CreatedByUserId = Guid.Parse("a0330da1-a9ba-4b8c-aa5b-fd805090050d"),
        };
}

using Hub.Models.Enums;
using Hub.Business.Identity;
using Hub.Models.Identity;
using Hub.Repositories.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class PasswordCredentialServiceTests
{
    private const string Password = "Una frase segura 2026";

    [Fact]
    public void Hash_IdenticalPasswords_UsesDifferentSaltsAndDoesNotStorePlaintext()
    {
        var service = CreateService();
        var account = CreateAccount();

        var firstHash = service.Hash(account, Password);
        var secondHash = service.Hash(account, Password);

        Assert.NotEqual(firstHash, secondHash);
        Assert.DoesNotContain(Password, firstHash, StringComparison.Ordinal);
        Assert.DoesNotContain(Password, secondHash, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_CorrectPassword_ReturnsSuccess()
    {
        var service = CreateService();
        var account = CreateAccount();
        var hash = service.Hash(account, Password);

        Assert.Equal(PasswordVerificationOutcome.Success, service.Verify(account, hash, Password));
    }

    [Fact]
    public void Verify_IncorrectPassword_ReturnsFailed()
    {
        var service = CreateService();
        var account = CreateAccount();
        var hash = service.Hash(account, Password);

        Assert.Equal(PasswordVerificationOutcome.Failed, service.Verify(account, hash, "Incorrecta 2026"));
    }

    [Fact]
    public void Verify_MalformedHash_ReturnsFailed()
    {
        var service = CreateService();

        Assert.Equal(
            PasswordVerificationOutcome.Failed,
            service.Verify(CreateAccount(), "not-a-valid-hash", Password));
    }

    [Fact]
    public void Verify_HashWithOlderParameters_RequestsRehash()
    {
        var account = CreateAccount();
        var oldHasher = new PasswordHasher<UserAccount>(
            Options.Create(new PasswordHasherOptions { IterationCount = 1_000 }));
        var oldHash = oldHasher.HashPassword(account, Password);
        var service = CreateService();

        Assert.Equal(
            PasswordVerificationOutcome.SuccessRehashNeeded,
            service.Verify(account, oldHash, Password));
    }

    private static PasswordCredentialService CreateService() =>
        new(new PasswordHasher<UserAccount>());

    private static UserAccount CreateAccount() =>
        new()
        {
            Id = Guid.Parse("ce82b164-a362-44c7-a6c7-226545ef8199"),
            Email = "synthetic@example.test",
            Role = UserRole.Coordination,
            Status = UserAccountStatus.Active,
            CreatedAtUtc = DateTimeOffset.UnixEpoch,
            CreatedByUserId = Guid.Parse("e8933b81-ece0-4bcf-96c6-375569d95e90"),
        };
}

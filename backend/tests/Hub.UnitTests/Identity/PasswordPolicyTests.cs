using Hub.Business.Identity;
using Xunit;

namespace Hub.UnitTests.Identity;

public sealed class PasswordPolicyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_EmptyPassword_ReturnsRequired(string? password)
    {
        Assert.Contains(PasswordPolicyError.Required, PasswordPolicy.Validate(password));
    }

    [Fact]
    public void Validate_PasswordBelowMinimum_ReturnsTooShort()
    {
        Assert.Contains(PasswordPolicyError.TooShort, PasswordPolicy.Validate("Abcdef1"));
    }

    [Fact]
    public void Validate_PasswordAtMinimum_AcceptsPassword()
    {
        Assert.Empty(PasswordPolicy.Validate("Abcdefg1"));
    }

    [Fact]
    public void Validate_PasswordAtMaximum_AcceptsPassword()
    {
        var password = "A" + new string('a', 126) + "1";

        Assert.Empty(PasswordPolicy.Validate(password));
    }

    [Fact]
    public void Validate_PasswordAboveMaximum_ReturnsTooLong()
    {
        var password = "A" + new string('a', 127) + "1";

        Assert.Contains(PasswordPolicyError.TooLong, PasswordPolicy.Validate(password));
    }

    [Theory]
    [InlineData("abcdefghijklmn1", PasswordPolicyError.MissingUppercase)]
    [InlineData("ABCDEFGHIJKLMN1", PasswordPolicyError.MissingLowercase)]
    [InlineData("Abcdefghijklmno", PasswordPolicyError.MissingDigit)]
    public void Validate_MissingRequiredCharacterClass_ReturnsSpecificError(
        string password,
        PasswordPolicyError expected)
    {
        Assert.Contains(expected, PasswordPolicy.Validate(password));
    }

    [Fact]
    public void Validate_SpacesAndSpecialCharacters_AcceptsPassword()
    {
        Assert.Empty(PasswordPolicy.Validate("Frase larga 2026!"));
    }

    [Fact]
    public void Validate_UnicodePasswordBelowMinimum_ReturnsTooShort()
    {
        Assert.Contains(PasswordPolicyError.TooShort, PasswordPolicy.Validate("Aaaaa1😀"));
    }

    [Fact]
    public void Validate_UnicodeCharacters_CountsCharactersInsteadOfUtf16Units()
    {
        var password = "A" + new string('a', 5) + "1😀";

        Assert.Empty(PasswordPolicy.Validate(password));
    }
}

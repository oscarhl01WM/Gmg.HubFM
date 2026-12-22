using System.Text;

namespace Hub.Business.Identity;

public enum PasswordPolicyError
{
    Required,
    TooShort,
    TooLong,
    MissingUppercase,
    MissingLowercase,
    MissingDigit,
}

public static class PasswordPolicy
{
    public static IReadOnlyList<PasswordPolicyError> Validate(string? password)
    {
        if (string.IsNullOrEmpty(password))
        {
            return [PasswordPolicyError.Required];
        }

        var length = 0;
        var hasUppercase = false;
        var hasLowercase = false;
        var hasDigit = false;

        // Contar puntos de código evita tratar un carácter Unicode como dos unidades UTF-16.
        foreach (var character in password.EnumerateRunes())
        {
            length++;
            hasUppercase |= Rune.IsUpper(character);
            hasLowercase |= Rune.IsLower(character);
            hasDigit |= Rune.IsDigit(character);
        }

        var errors = new List<PasswordPolicyError>();

        if (length < 15)
        {
            errors.Add(PasswordPolicyError.TooShort);
        }

        if (length > 128)
        {
            errors.Add(PasswordPolicyError.TooLong);
        }

        if (!hasUppercase)
        {
            errors.Add(PasswordPolicyError.MissingUppercase);
        }

        if (!hasLowercase)
        {
            errors.Add(PasswordPolicyError.MissingLowercase);
        }

        if (!hasDigit)
        {
            errors.Add(PasswordPolicyError.MissingDigit);
        }

        return errors;
    }
}

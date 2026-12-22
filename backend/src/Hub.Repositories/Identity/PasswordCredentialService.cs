using Hub.Business.Identity;
using Hub.Models.Identity;
using Microsoft.AspNetCore.Identity;

namespace Hub.Repositories.Identity;

public sealed class PasswordCredentialService(IPasswordHasher<UserAccount> passwordHasher)
    : IPasswordCredentialService
{
    public string Hash(UserAccount account, string password)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(password);

        return passwordHasher.HashPassword(account, password);
    }

    public PasswordVerificationOutcome Verify(UserAccount account, string passwordHash, string password)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(passwordHash);
        ArgumentNullException.ThrowIfNull(password);

        try
        {
            return passwordHasher.VerifyHashedPassword(account, passwordHash, password) switch
            {
                PasswordVerificationResult.Success => PasswordVerificationOutcome.Success,
                PasswordVerificationResult.SuccessRehashNeeded => PasswordVerificationOutcome.SuccessRehashNeeded,
                _ => PasswordVerificationOutcome.Failed,
            };
        }
        catch (FormatException)
        {
            // Una credencial almacenada malformada nunca debe autenticar a la persona.
            return PasswordVerificationOutcome.Failed;
        }
    }
}

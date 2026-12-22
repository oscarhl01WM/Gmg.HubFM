using Hub.Models.Identity;

namespace Hub.Business.Identity;

public enum PasswordVerificationOutcome
{
    Failed,
    Success,
    SuccessRehashNeeded,
}

public interface IPasswordCredentialService
{
    string Hash(UserAccount account, string password);

    PasswordVerificationOutcome Verify(UserAccount account, string passwordHash, string password);
}

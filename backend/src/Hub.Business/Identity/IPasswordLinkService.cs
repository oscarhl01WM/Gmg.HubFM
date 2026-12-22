namespace Hub.Business.Identity;

public enum PasswordLinkPurpose
{
    InitialPassword = 1,
    Reactivation = 2,
    Recovery = 3,
}

public sealed class IssuedPasswordLink
{
    // El valor es sensible y solo se conserva en memoria hasta enviarlo.
    public required string Token { get; init; }

    public required DateTimeOffset ExpiresAtUtc { get; init; }
}

public interface IPasswordLinkService
{
    // La emisión invalida el enlace previo antes de intentar el envío.
    Task<IssuedPasswordLink> IssueAsync(
        Guid accountId,
        PasswordLinkPurpose purpose,
        TimeSpan lifetime,
        CancellationToken cancellationToken);

    // El consumo debe coordinarse atómicamente con el cambio de credencial.
    Task<bool> TryConsumeAsync(Guid accountId, string token, CancellationToken cancellationToken);

    Task InvalidateAsync(Guid accountId, CancellationToken cancellationToken);
}

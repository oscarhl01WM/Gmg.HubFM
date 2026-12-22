using Hub.Business.Identity;

namespace Hub.Repositories.Identity;

// En esta entrega no existen enlaces almacenados ni se permite emitirlos.
public sealed class DeferredPasswordLinkService : IPasswordLinkService
{
    public Task<IssuedPasswordLink> IssueAsync(Guid accountId, PasswordLinkPurpose purpose, TimeSpan lifetime, CancellationToken cancellationToken) =>
        throw new NotSupportedException("La funcionalidad de correo está pendiente.");

    public Task<bool> TryConsumeAsync(Guid accountId, string token, CancellationToken cancellationToken) => Task.FromResult(false);

    public Task InvalidateAsync(Guid accountId, CancellationToken cancellationToken) => Task.CompletedTask;
}

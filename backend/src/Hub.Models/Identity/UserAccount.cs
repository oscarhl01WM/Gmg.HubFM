using Hub.Models.Enums;

namespace Hub.Models.Identity;

public sealed class UserAccount
{
    public required Guid Id { get; init; }

    public required string Email { get; set; }

    public required UserRole Role { get; set; }

    public required UserAccountStatus Status { get; set; }

    public string? PasswordHash { get; set; }

    // Una contraseña temporal solo habilita el flujo de cambio de contraseña.
    public bool MustChangePassword { get; set; }

    public bool CanEditAcrossPortfolios { get; set; } = false;

    public required DateTimeOffset CreatedAtUtc { get; init; }

    // El primer Super admin se aprovisionará por TI y puede no tener actor de la aplicación.
    public Guid? CreatedByUserId { get; init; }

    public bool CanSignIn() =>
        Status == UserAccountStatus.Active && !string.IsNullOrWhiteSpace(PasswordHash);
}

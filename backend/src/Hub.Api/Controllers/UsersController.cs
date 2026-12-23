using Hub.Models.Enums;
using System.Security.Claims;
using Hub.Business.Identity;
using Hub.Business.Users;
using Hub.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hub.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
[Route("api/v1/admin/users")]
public sealed class UsersController(
    IUserAccountRepository accounts,
    CreateTemporaryUserService create,
    EditUserRoleService edit,
    DeactivateUserService deactivate,
    ReactivateTemporaryUserService reactivate,
    SetCrossPortfolioEditService crossPortfolioEdit) : ControllerBase
{
    public sealed record CreateRequest(string Email, string Role, string TemporaryPassword);
    public sealed record UpdateRoleRequest(string Role);
    public sealed record ReactivateRequest(string TemporaryPassword);
    public sealed record UpdateCrossPortfolioEditRequest(bool? Enabled);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var users = await accounts.ListAsync(cancellationToken);
        return Ok(users.Select(user => new { user.Id, user.Email, role = user.Role.ToString(), status = user.Status.ToString(), user.MustChangePassword, user.CanEditAcrossPortfolios }));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actorId)) return Unauthorized();
        if (!Enum.TryParse<UserRole>(request.Role, out var role) || !Enum.IsDefined(role)) return BadRequest(new { message = "Perfil inválido." });
        return ToActionResult(await create.CreateAsync(actorId, request.Email, role, request.TemporaryPassword, cancellationToken));
    }

    [HttpPatch("{id:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, [FromBody] UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actorId)) return Unauthorized();
        if (!Enum.TryParse<UserRole>(request.Role, out var role) || !Enum.IsDefined(role)) return BadRequest(new { message = "Perfil inválido." });
        return ToActionResult(await edit.ChangeRoleAsync(actorId, id, role, cancellationToken));
    }

    [HttpPost("{id:guid}/deactivation")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actorId)) return Unauthorized();
        return ToActionResult(await deactivate.DeactivateAsync(actorId, id, cancellationToken));
    }

    [HttpPost("{id:guid}/reactivation")]
    public async Task<IActionResult> Reactivate(Guid id, [FromBody] ReactivateRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actorId)) return Unauthorized();
        return ToActionResult(await reactivate.ReactivateAsync(actorId, id, request.TemporaryPassword, cancellationToken));
    }

    /// <summary>Concede o retira el permiso individual de edición de cualquier cartera a Coordinación.</summary>
    [HttpPatch("{id:guid}/cross-portfolio-edit")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ChangeCrossPortfolioEdit(Guid id, [FromBody] UpdateCrossPortfolioEditRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryActor(out var actorId)) return Unauthorized();
        if (request.Enabled is not bool enabled) return BadRequest(new { message = "Indica si el permiso debe quedar activo." });
        return ToActionResult(await crossPortfolioEdit.SetAsync(actorId, id, enabled, cancellationToken));
    }

    private bool TryActor(out Guid actorId) => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out actorId);

    private IActionResult ToActionResult(IdentityResult result) => result switch
    {
        IdentityResult.Success => NoContent(),
        IdentityResult.NotAuthorized => Forbid(),
        IdentityResult.NotFound => NotFound(),
        IdentityResult.IneligibleTarget => Conflict(new { message = "Solo se puede cambiar el permiso de una cuenta activa de Coordinación." }),
        IdentityResult.DuplicateEmail => Conflict(new { message = "El correo ya pertenece a otra cuenta activa o pendiente." }),
        IdentityResult.LastActiveSuperAdmin => Conflict(new { message = "Debe permanecer al menos un Super admin activo." }),
        IdentityResult.ConcurrentChange => Conflict(new { message = "Ocurrió un cambio simultáneo. Actualiza e inténtalo de nuevo." }),
        _ => BadRequest(new { message = "Revisa los datos proporcionados." }),
    };
}

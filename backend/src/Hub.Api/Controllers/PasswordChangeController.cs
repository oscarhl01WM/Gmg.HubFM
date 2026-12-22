using System.Security.Claims;
using Hub.Business.Identity;
using Hub.Business.PasswordRecovery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hub.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/auth/password-changes")]
public sealed class PasswordChangeController(ChangePasswordService change) : ControllerBase
{
    public sealed record ChangeRequest(string CurrentPassword, string NewPassword);

    [HttpPost]
    public async Task<IActionResult> Change([FromBody] ChangeRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)) return Unauthorized();
        var result = await change.ChangeAsync(accountId, request.CurrentPassword, request.NewPassword, cancellationToken);
        if (result == IdentityResult.NotAuthorized) return Unauthorized();
        if (result != IdentityResult.Success) return BadRequest(new { message = "No fue posible cambiar la contraseña. Verifica la contraseña actual y los requisitos de la nueva." });
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}

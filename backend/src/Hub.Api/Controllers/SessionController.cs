using System.Security.Claims;
using Hub.Business.Identity;
using Hub.Models.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hub.Api.Controllers;

[ApiController]
[Route("api/v1/auth/session")]
public sealed class SessionController(LoginService login, IUserSessionRepository sessions, IIdentityUnitOfWork unitOfWork, IClock clock) : ControllerBase
{
    public sealed record LoginRequest(string Email, string Password);

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> SignIn([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await login.LoginAsync(request.Email, request.Password, cancellationToken);
        if (result.Result != IdentityResult.Success || result.Account is null || result.Session is null)
        {
            return Unauthorized(new { message = "Credenciales inválidas." });
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, result.Account.Id.ToString()),
            new Claim(ClaimTypes.Role, result.Account.Role.ToString()),
            new Claim("sid", result.Session.Id.ToString()),
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
            new AuthenticationProperties { ExpiresUtc = result.Session.ExpiresAtUtc, IsPersistent = false });
        return Ok(new { role = result.Account.Role.ToString(), mustChangePassword = result.Account.MustChangePassword });
    }

    [Authorize]
    [HttpGet]
    public IActionResult Current() => Ok(new
    {
        email = HttpContext.Items["AuthenticatedEmail"] as string,
        role = User.FindFirstValue(ClaimTypes.Role),
        mustChangePassword = HttpContext.Items["MustChangePassword"] is true,
    });

    [Authorize]
    [HttpDelete]
    public async Task<IActionResult> SignOut(CancellationToken cancellationToken)
    {
        if (Guid.TryParse(User.FindFirstValue("sid"), out var sessionId))
        {
            var result = await unitOfWork.ExecuteAtomicallyAsync(async token =>
            {
                var session = await sessions.FindByIdAsync(sessionId, token);
                if (session is not null) session.RevokedAtUtc = clock.UtcNow;
                return IdentityResult.Success;
            }, cancellationToken);
            if (result != IdentityResult.Success) return Conflict(new { message = "No fue posible cerrar la sesión. Inténtalo de nuevo." });
        }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}

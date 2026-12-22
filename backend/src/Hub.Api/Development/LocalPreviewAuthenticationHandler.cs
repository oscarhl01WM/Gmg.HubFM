using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Hub.Api.Development;

/// <summary>Usuario simulado exclusivamente para el endpoint local de desarrollo.</summary>
public sealed class LocalPreviewAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IWebHostEnvironment environment,
    IConfiguration configuration) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var allowed = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        if (!LocalPreviewAccess.IsAllowed(environment.IsDevelopment(), Context.Connection.RemoteIpAddress,
            Request.Host.Host, Request.Headers.Origin.ToString(), Request.Headers["X-Hub-Local-Preview"].ToString(), allowed))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, "local-development-admin"), new Claim(ClaimTypes.Role, "SuperAdmin") };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }
}

using System.Security.Claims;
using Hub.Api.Observability;
using Hub.Business.Identity;
using Hub.Business.PasswordRecovery;
using Hub.Business.Users;
using Hub.Models.Identity;
using Hub.Repositories.Identity;
using Hub.Repositories.Persistence;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddDbContext<HubDbContext>((services, options) =>
{
    var connection = services.GetRequiredService<IConfiguration>().GetConnectionString("Hub");
    if (string.IsNullOrWhiteSpace(connection)) throw new InvalidOperationException("Falta configurar ConnectionStrings:Hub.");
    options.UseSqlServer(connection, sql => sql.MigrationsAssembly("Hub.Migrations"));
});
builder.Services.AddScoped<IUserAccountRepository, UserAccountRepository>();
builder.Services.AddScoped<UserSessionRepository>();
builder.Services.AddScoped<IUserSessionRepository>(services => services.GetRequiredService<UserSessionRepository>());
builder.Services.AddScoped<ISessionRevoker>(services => services.GetRequiredService<UserSessionRepository>());
builder.Services.AddScoped<IIdentityUnitOfWork, IdentityUnitOfWork>();
builder.Services.AddScoped<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.AddScoped<IPasswordCredentialService, PasswordCredentialService>();
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<ISecurityEventSink, SecurityEventSink>();
builder.Services.AddScoped<LoginService>();
builder.Services.AddScoped<CreateTemporaryUserService>();
builder.Services.AddScoped<EditUserRoleService>();
builder.Services.AddScoped<DeactivateUserService>();
builder.Services.AddScoped<ReactivateTemporaryUserService>();
builder.Services.AddScoped<IPasswordLinkService, DeferredPasswordLinkService>();
builder.Services.AddScoped<ChangePasswordService>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "__Host-HubSession";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.Path = "/";
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = StatusCodes.Status401Unauthorized; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = StatusCodes.Status403Forbidden; return Task.CompletedTask; };
    options.Events.OnValidatePrincipal = async context =>
    {
        var principal = context.Principal;
        if (!Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId)
            || !Guid.TryParse(principal.FindFirstValue("sid"), out var sessionId))
        {
            context.RejectPrincipal();
            return;
        }
        var session = await context.HttpContext.RequestServices.GetRequiredService<IUserSessionRepository>().FindByIdAsync(sessionId, context.HttpContext.RequestAborted);
        var account = await context.HttpContext.RequestServices.GetRequiredService<IUserAccountRepository>().FindByIdAsync(accountId, context.HttpContext.RequestAborted);
        var now = context.HttpContext.RequestServices.GetRequiredService<IClock>().UtcNow;
        if (session is null || session.UserId != accountId || session.RevokedAtUtc is not null || session.ExpiresAtUtc <= now
            || account is null || !account.CanSignIn() || principal.FindFirstValue(ClaimTypes.Role) != account.Role.ToString())
        {
            context.RejectPrincipal();
            return;
        }
        context.HttpContext.Items["MustChangePassword"] = account.MustChangePassword;
        context.HttpContext.Items["AuthenticatedEmail"] = account.Email;
    };
});
builder.Services.AddAuthorization();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
    });
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseHttpsRedirection();

if (allowedOrigins.Length > 0)
{
    app.UseCors();
}

// Las operaciones mutables admiten únicamente orígenes del frontend configurados.
app.Use(async (context, next) =>
{
    if (HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method)
        || HttpMethods.IsPatch(context.Request.Method) || HttpMethods.IsDelete(context.Request.Method))
    {
        var origin = context.Request.Headers.Origin.ToString();
        if (string.IsNullOrWhiteSpace(origin) || !allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    await next();
});

app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true && context.Items["MustChangePassword"] is true)
    {
        var path = context.Request.Path;
        var allowed = path.Equals("/api/v1/auth/password-changes", StringComparison.OrdinalIgnoreCase)
            || path.Equals("/api/v1/auth/session", StringComparison.OrdinalIgnoreCase);
        if (!allowed)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
    }
    await next();
});
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Hub API v1"));
}

app.MapControllers();
app.Run();

public partial class Program
{
}


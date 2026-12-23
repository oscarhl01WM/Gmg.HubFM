using System.Security.Claims;
using System.Net.Http.Headers;
using Hub.Api.Observability;
using Hub.Api.ActivityTypes;
using Hub.Api.Development;
using Hub.Api.Students;
using Hub.Api.Sync;
using Hub.Business.Sync;
using Hub.Business.ActivityTypes;
using Hub.Business.Authorization;
using Hub.Business.Coverages;
using Hub.Business.Identity;
using Hub.Business.PasswordRecovery;
using Hub.Business.Users;
using Hub.Business.Students;
using Hub.Models.Identity;
using Hub.Models.Enums;
using Hub.Repositories.Identity;
using Hub.Repositories.ActivityTypes;
using Hub.Repositories.Coverages;
using Hub.Repositories.Persistence;
using Hub.Repositories.Students;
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
builder.Services.AddScoped<ISecurityEventRepository, SecurityEventRepository>();
builder.Services.AddScoped<ICoverageAuthorizationReader, CoverageAuthorizationReader>();
builder.Services.AddScoped<ICoverageRepository, CoverageRepository>();
builder.Services.AddScoped<ICoverageUnitOfWork, CoverageUnitOfWork>();
builder.Services.AddScoped<LocalDateProvider>();
builder.Services.AddScoped<ManageCoverageService>();
builder.Services.AddScoped<BusinessAuthorizationService>();
builder.Services.AddScoped<BusinessBatchAuthorizationService>();
builder.Services.AddScoped<StudentRepository>();
builder.Services.AddScoped<IStudentIdentityRepository>(services => services.GetRequiredService<StudentRepository>());
builder.Services.AddScoped<IStudentIdentityLookup>(services => services.GetRequiredService<StudentRepository>());
builder.Services.AddScoped<IStudentDirectoryRepository>(services => services.GetRequiredService<StudentRepository>());
builder.Services.AddScoped<SyncStudentIdentityService>();
builder.Services.AddScoped<IActivityTypeRepository, ActivityTypeRepository>();
builder.Services.AddScoped<CreateActivityTypeService>();
builder.Services.AddScoped<ActivityTypeQueryService>();
builder.Services.AddScoped<SynchronizeActivityTypesService>();
builder.Services.AddHttpClient("HubSpotActivityProperties", (services, client) =>
{
    client.BaseAddress = new Uri("https://api.hubapi.com/");
    var serviceKey = services.GetRequiredService<IConfiguration>()["HubSpot:ServiceKey"];
    if (!string.IsNullOrWhiteSpace(serviceKey)) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", serviceKey);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
builder.Services.AddScoped<IActivityTypePropertyReader>(services => new HubSpotPropertyClient(
    services.GetRequiredService<IHttpClientFactory>().CreateClient("HubSpotActivityProperties")));
builder.Services.AddHttpClient("HubSpotProfiles", (services, client) =>
{
    client.BaseAddress = new Uri("https://api.hubapi.com/");
    var serviceKey = services.GetRequiredService<IConfiguration>()["HubSpot:ServiceKey"];
    if (!string.IsNullOrWhiteSpace(serviceKey)) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", serviceKey);
}).RemoveAllLoggers();
builder.Services.AddHttpClient("HubSpotSync", (services, client) =>
{
    client.BaseAddress = new Uri("https://api.hubapi.com/");
    var serviceKey = services.GetRequiredService<IConfiguration>()["HubSpot:ServiceKey"];
    if (!string.IsNullOrWhiteSpace(serviceKey)) client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", serviceKey);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }).RemoveAllLoggers();
builder.Services.AddScoped(services => new HubSpotProfileClient(
    services.GetRequiredService<IHttpClientFactory>().CreateClient("HubSpotProfiles"),
    pipelineId: services.GetRequiredService<IConfiguration>()["HubSpot:PipelineId"]));
builder.Services.AddScoped<IStudentProfileReader>(services => services.GetRequiredService<HubSpotProfileClient>());
builder.Services.AddScoped<IStudentStateReader>(services => services.GetRequiredService<HubSpotProfileClient>());
builder.Services.AddScoped<IStudentOwnerLookup>(services => new HubSpotOwnerLookupClient(
    services.GetRequiredService<IHttpClientFactory>().CreateClient("HubSpotProfiles")));
builder.Services.AddScoped<StudentDirectoryService>();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<ILocalPreviewProcess, LocalHubSpotPreview>();
    builder.Services.AddSingleton<LocalPreviewRunner>();
    builder.Services.AddSingleton<ILocalSyncBatchProcess, HubSpotSyncSource>();
    builder.Services.AddSingleton<LocalStudentSyncCoordinator>();
}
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
builder.Services.AddScoped<SetCrossPortfolioEditService>();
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
    app.MapPost("/api/v1/development/hubspot-preview", async (HttpContext context, LocalPreviewRunner runner) =>
    {
        if (!LocalPreviewAccess.IsAllowed(true, context.Connection.RemoteIpAddress, context.Request.Host.Host,
                context.Request.Headers.Origin.ToString(), context.Request.Headers["X-Hub-Local-Preview"].ToString(), allowedOrigins))
            return Results.Forbid();
        return await LocalPreviewEndpoint.HandleAsync(runner, context);
    }).RequireAuthorization(policy => policy.RequireAuthenticatedUser().RequireRole(nameof(UserRole.SuperAdmin)));

    app.MapPost("/api/v1/student-synchronizations", async (HttpContext context, LocalStudentSyncCoordinator coordinator) =>
    {
        if (!Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var actorId)) return Results.Unauthorized();
        var result = await coordinator.StartAsync(actorId, context.RequestAborted);
        return result.Status switch
        {
            LocalStartStatus.Started => Results.Accepted($"/api/v1/student-synchronizations/{result.ExecutionId}",
                new { executionId = result.ExecutionId, status = "running" }),
            LocalStartStatus.AlreadyRunning => Results.Problem(statusCode: 409, title: "Ya hay una sincronización en curso."),
            _ => Results.Problem(statusCode: 503, title: "La sincronización no está disponible.")
        };
    }).RequireAuthorization(policy => policy.RequireAuthenticatedUser().RequireRole(nameof(UserRole.SuperAdmin)));

    app.MapGet("/api/v1/student-synchronizations/latest", async (HttpContext context, LocalStudentSyncCoordinator coordinator) =>
    {
        try
        {
            var run = await coordinator.GetLatestAsync(context.RequestAborted);
            return run is null ? Results.NoContent() : Results.Ok(run);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception) { return Results.Problem(statusCode: 503, title: "La sincronización no está disponible."); }
    }).RequireAuthorization(policy => policy.RequireAuthenticatedUser().RequireRole(nameof(UserRole.SuperAdmin)));

    app.MapGet("/api/v1/student-synchronizations/{id:guid}", async (Guid id, HttpContext context, LocalStudentSyncCoordinator coordinator) =>
    {
        try
        {
            var run = await coordinator.GetAsync(id, context.RequestAborted);
            return run is null ? Results.NotFound() : Results.Ok(run);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { throw; }
        catch (Exception) { return Results.Problem(statusCode: 503, title: "La sincronización no está disponible."); }
    }).RequireAuthorization(policy => policy.RequireAuthenticatedUser().RequireRole(nameof(UserRole.SuperAdmin)));
}

app.MapControllers();
app.Run();

public partial class Program
{
}

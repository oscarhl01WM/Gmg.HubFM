using Hub.Api.Development;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddAuthentication("LocalPreview")
        .AddScheme<AuthenticationSchemeOptions, LocalPreviewAuthenticationHandler>("LocalPreview", _ => { });
    builder.Services.AddAuthorizationBuilder().AddPolicy("LocalPreview", policy =>
        policy.AddAuthenticationSchemes("LocalPreview").RequireAuthenticatedUser().RequireRole("SuperAdmin"));
    builder.Services.AddSingleton<ILocalPreviewProcess, LocalWorkerPreviewProcess>();
    builder.Services.AddSingleton<LocalPreviewRunner>();
}

// Register Business services and Repository implementations here as they are introduced.

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddDefaultPolicy(policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
    });
}

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseWhen(context => !app.Environment.IsDevelopment() ||
    !context.Request.Path.StartsWithSegments("/api/v1/development/hubspot-preview"),
    branch => branch.UseHttpsRedirection());

if (allowedOrigins.Length > 0)
{
    app.UseCors();
}

if (app.Environment.IsDevelopment())
{
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Hub API v1"));
    app.MapPost("/api/v1/development/hubspot-preview", LocalPreviewEndpoint.HandleAsync).RequireAuthorization("LocalPreview");
}

app.MapControllers();
app.Run();

public partial class Program
{
}


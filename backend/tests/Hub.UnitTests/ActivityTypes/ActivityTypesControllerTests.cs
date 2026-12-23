using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Hub.Business.ActivityTypes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypesControllerTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void ValidCompletionChoicePassesValidationAndIsNotReplaced(bool isLocal, bool required)
    {
        var json = $$"""{"isLocal":{{isLocal.ToString().ToLowerInvariant()}},"isRequiredForCompletion":{{required.ToString().ToLowerInvariant()}}}""";
        var request = JsonSerializer.Deserialize<CreateSpecialPropertyRequest>(json, JsonOptions)!;
        var errors = new List<ValidationResult>();

        Assert.True(Validator.TryValidateObject(request, new ValidationContext(request), errors, true));
        Assert.Equal(isLocal, request.IsLocal);
        Assert.Equal(required, request.IsRequiredForCompletion);
        Assert.Null(ApplyInvalidModelFilter(new ModelStateDictionary()));
    }

    [Theory]
    [InlineData("{\"isLocal\":true}")]
    [InlineData("{\"isLocal\":false,\"isRequiredForCompletion\":null}")]
    [InlineData("{\"isLocal\":true,\"isRequiredForCompletion\":\"false\"}")]
    [InlineData("{\"isLocal\":false,\"isRequiredForCompletion\":0}")]
    public void InvalidCompletionChoiceProducesBadRequestInSyntheticMvcContext(string json)
    {
        var modelState = new ModelStateDictionary();
        try
        {
            var request = JsonSerializer.Deserialize<CreateSpecialPropertyRequest>(json, JsonOptions)!;
            var errors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, true))
                foreach (var error in errors) modelState.AddModelError(nameof(request.IsRequiredForCompletion), error.ErrorMessage ?? "Valor inválido.");
        }
        catch (JsonException) { modelState.AddModelError(nameof(CreateSpecialPropertyRequest.IsRequiredForCompletion), "Valor inválido."); }

        var response = Assert.IsType<BadRequestObjectResult>(ApplyInvalidModelFilter(modelState));
        Assert.Equal(StatusCodes.Status400BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(true, "")]
    [InlineData(false, "")]
    [InlineData(true, ",\"isRequiredForCompletion\":null")]
    [InlineData(false, ",\"isRequiredForCompletion\":null")]
    [InlineData(true, ",\"isRequiredForCompletion\":\"false\"")]
    [InlineData(false, ",\"isRequiredForCompletion\":\"false\"")]
    public void LocalAndRemoteRequestsRejectMissingNullOrNonBooleanCompletionChoice(bool isLocal, string fragment)
    {
        var modelState = new ModelStateDictionary();
        var json = $$"""{"isLocal":{{isLocal.ToString().ToLowerInvariant()}}{{fragment}}}""";
        try
        {
            var request = JsonSerializer.Deserialize<CreateSpecialPropertyRequest>(json, JsonOptions)!;
            var errors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(request, new ValidationContext(request), errors, true))
                foreach (var error in errors) modelState.AddModelError(nameof(request.IsRequiredForCompletion), error.ErrorMessage ?? "Valor inválido.");
        }
        catch (JsonException) { modelState.AddModelError(nameof(CreateSpecialPropertyRequest.IsRequiredForCompletion), "Valor inválido."); }

        Assert.Equal(StatusCodes.Status400BadRequest, Assert.IsType<BadRequestObjectResult>(ApplyInvalidModelFilter(modelState)).StatusCode);
    }

    // Este contexto aislado comprueba el filtro; no sustituye una prueba HTTP completa.
    private static IActionResult? ApplyInvalidModelFilter(ModelStateDictionary modelState)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddControllers();
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;
        var filter = new ModelStateInvalidFilter(options, NullLogger<ModelStateInvalidFilter>.Instance);
        var http = new DefaultHttpContext { RequestServices = provider };
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor(), modelState);
        var context = new ActionExecutingContext(action, [], new Dictionary<string, object?>(), new object());
        filter.OnActionExecuting(context);
        return context.Result;
    }
}

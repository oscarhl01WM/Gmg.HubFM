using System.Text.Json;
using System.ComponentModel.DataAnnotations;
using Hub.Business.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ActivityTypeContractTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Theory]
    [InlineData("{}", null)]
    [InlineData("{\"isRequiredForCompletion\":null}", null)]
    [InlineData("{\"isRequiredForCompletion\":false}", false)]
    [InlineData("{\"isRequiredForCompletion\":true}", true)]
    public void CompletionRequirementKeepsMissingDistinctFromFalse(string json, bool? expected)
    {
        var request = JsonSerializer.Deserialize<CreateSpecialPropertyRequest>(json, JsonOptions)!;
        Assert.Equal(expected, request.IsRequiredForCompletion);
    }

    [Theory]
    [InlineData("{\"isRequiredForCompletion\":\"false\"}")]
    [InlineData("{\"isRequiredForCompletion\":0}")]
    public void CompletionRequirementRejectsNonBooleanJson(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateSpecialPropertyRequest>(json, JsonOptions));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void ValidationRequiresAChoiceButAcceptsEitherBoolean(bool? required, bool expectedValid)
    {
        var request = new CreateSpecialPropertyRequest { IsLocal = true, IsRequiredForCompletion = required };
        var errors = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(request, new ValidationContext(request), errors, validateAllProperties: true);

        Assert.Equal(expectedValid, valid);
        if (!expectedValid) Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.IsRequiredForCompletion)));
    }
}

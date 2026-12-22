using Hub.Business.Students;
using Xunit;

namespace Hub.UnitTests.Students;

public sealed class ActiveBusinessTests
{
    [Theory]
    [InlineData("Activo")]
    [InlineData("Egresado")]
    [InlineData("Excluido")]
    [InlineData("Retiro voluntario")]
    public void ValidStates_AreAccepted(string state)
    {
        var result = ActiveBusinessValidator.Validate([new("deal", "contact", state)], true);
        Assert.Equal(BusinessValidation.Valid, result["deal"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("activo")]
    [InlineData("Desconocido")]
    public void UnknownState_IsRejected(string? state)
    {
        var result = ActiveBusinessValidator.Validate([new("deal", "contact", state)], true);
        Assert.Equal(BusinessValidation.InvalidState, result["deal"]);
    }

    [Fact]
    public void MultipleActiveDealsForContact_AreBothConflicts()
    {
        var result = ActiveBusinessValidator.Validate(
        [
            new("deal-a", "contact-a", "Activo"),
            new("deal-b", "contact-a", "Activo"),
            new("deal-c", "contact-a", "Egresado"),
            new("deal-d", "contact-b", "Activo")
        ], true);

        Assert.Equal(BusinessValidation.ConflictingActiveDeal, result["deal-a"]);
        Assert.Equal(BusinessValidation.ConflictingActiveDeal, result["deal-b"]);
        Assert.Equal(BusinessValidation.Valid, result["deal-c"]);
        Assert.Equal(BusinessValidation.Valid, result["deal-d"]);
    }

    [Fact]
    public void IncompleteRead_CannotEstablishUniqueness()
    {
        var result = ActiveBusinessValidator.Validate([new("deal", "contact", "Activo")], false);
        Assert.Equal(BusinessValidation.IncompleteRead, result["deal"]);
    }

    [Fact]
    public void UnknownState_PreventsConclusionsForSameContact()
    {
        var result = ActiveBusinessValidator.Validate(
            [new("deal-a", "contact-a", "Activo"), new("deal-b", "contact-a", null),
                new("deal-c", "contact-b", "Activo"), new("historic", "contact-a", "Egresado")], true);

        Assert.Equal(BusinessValidation.IncompleteRead, result["deal-a"]);
        Assert.Equal(BusinessValidation.InvalidState, result["deal-b"]);
        Assert.Equal(BusinessValidation.Valid, result["deal-c"]);
        Assert.Equal(BusinessValidation.Valid, result["historic"]);
    }

    [Fact]
    public void RepeatedDealIds_AreRejectedInsteadOfOverwritingEvidence()
    {
        Assert.Throws<ArgumentException>(() => ActiveBusinessValidator.Validate(
            [new("deal", "contact-a", "Activo"), new("deal", "contact-b", "Activo")], true));
    }
}

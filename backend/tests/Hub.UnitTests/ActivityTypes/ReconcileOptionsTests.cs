using Hub.Business.ActivityTypes;
using Hub.Models.ActivityTypes;
using Xunit;

namespace Hub.UnitTests.ActivityTypes;

public sealed class ReconcileOptionsTests
{
    [Fact]
    public void ReconciliationPreservesIdentityAndHandlesLabelsVisibilityAndAbsence()
    {
        ActivityOption[] previous = [new("a", "Anterior", false), new("b", "Oculta", false),
            new("c", "Ausente", false), new("d", "Vuelve", true)];
        RemoteActivityOption[] incoming = [new("a", "Actual", false), new("b", "Oculta", true),
            new("d", "Vuelve", false), new("e", "Nueva", false), new("f", "Nueva oculta", true)];

        var result = ReconcileOptions.Apply(previous, incoming, isValid: true);

        Assert.Equal(new[] { "a", "b", "c", "d", "e", "f" }, result.Select(option => option.Value));
        Assert.Equal("Actual", result[0].Label);
        Assert.Equal(new[] { false, true, true, false, false, true }, result.Select(option => option.Hidden));
        Assert.False(previous[1].Hidden);
    }

    [Fact]
    public void ValidEmptyListHidesWithoutDeleting()
    {
        var result = ReconcileOptions.Apply([new("a", "Anterior", false)], [], isValid: true);
        var option = Assert.Single(result);
        Assert.Equal("a", option.Value);
        Assert.True(option.Hidden);
    }

    [Fact]
    public void ArchivedOptionKeepsItsValueAndCopiesReturnedHiddenFlag()
    {
        var before = new[] { new ActivityOption("opcion_a", "Opción A", false) };
        var archived = ReconcileOptions.Apply(before, [new("opcion_a", "Opción A", true)], isValid: true);
        Assert.True(Assert.Single(archived).Hidden);

        var restored = ReconcileOptions.Apply(archived, [new("opcion_a", "Opción A", false)], isValid: true);
        Assert.Equal("opcion_a", Assert.Single(restored).Value);
        Assert.False(restored[0].Hidden);
    }

    [Fact]
    public void InvalidResponseIsRejectedWithoutChangingPriorOptions()
    {
        ActivityOption[] previous = [new("a", "Anterior", false)];
        Assert.Throws<InvalidOperationException>(() => ReconcileOptions.Apply(previous, [], isValid: false));
        Assert.False(previous[0].Hidden);
    }

    [Fact]
    public void RepeatedReconciliationIsIdempotent()
    {
        RemoteActivityOption[] incoming = [new("a", "Actual", false)];
        var first = ReconcileOptions.Apply([new("a", "Anterior", false)], incoming, true);
        var second = ReconcileOptions.Apply(first, incoming, true);
        Assert.Equal(first, second);
    }

    [Fact]
    public void DuplicateRemoteValuesAreRejected()
    {
        RemoteActivityOption[] incoming = [new("a", "Uno", false), new("a", "Dos", false)];
        Assert.Throws<ArgumentException>(() => ReconcileOptions.Apply([], incoming, true));
    }

    [Fact]
    public void DuplicateStoredValuesAreRejected()
    {
        ActivityOption[] previous = [new("a", "Uno", true), new("a", "Dos", false)];
        Assert.Throws<ArgumentException>(() => ReconcileOptions.Apply(previous, [], true));
    }

    [Fact]
    public void NullListsAreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => ReconcileOptions.Apply(null!, [], true));
        Assert.Throws<ArgumentNullException>(() => ReconcileOptions.Apply([], null!, true));
    }

    [Fact]
    public void ValuesUseIdentityRatherThanDisplayLabelOrCaseFolding()
    {
        var result = ReconcileOptions.Apply([new("A", "Misma", false)], [new("a", "Misma", false)], true);
        Assert.Equal(2, result.Count);
        Assert.True(result[0].Hidden);
        Assert.False(result[1].Hidden);
    }
}

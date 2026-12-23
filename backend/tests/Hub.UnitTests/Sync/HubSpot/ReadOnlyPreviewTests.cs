using Hub.Business.Sync.HubSpot;
using Hub.Api.Development;
using Xunit;

namespace Hub.UnitTests.Sync.HubSpot;

public sealed class ReadOnlyPreviewTests
{
    [Fact]
    public async Task CompletedRead_PrintsOnlyAggregatedCounts()
    {
        var reader = new Reader(new([
            new("deal-private-a", "Activo", ["contact-private-a"]),
            new("deal-private-b", "Egresado", []),
            new("deal-private-c", "desconocido", ["contact-private-a", "contact-private-b"])
        ], true));
        var output = new StringWriter();

        var exitCode = await new ReadOnlyPreview(reader).RunAsync(output, default);
        var text = output.ToString();

        Assert.Equal(0, exitCode);
        Assert.Contains("Lectura completa", text);
        Assert.Contains("Negocios encontrados: 3", text);
        Assert.Contains("Los negocios archivados no se consultan", text);
        Assert.Contains("Estado desconocido o vacío: 1", text);
        Assert.Contains("Sin contacto: 1", text);
        Assert.Contains("Con varios contactos: 1", text);
        Assert.DoesNotContain("deal-private", text);
        Assert.DoesNotContain("contact-private", text);
        Assert.DoesNotContain("Negocios activos en conflicto dentro del pipeline:", text);
        Assert.Contains("No es posible comprobar todos los conflictos", text);
    }

    [Fact]
    public async Task IncompleteRead_HasNonzeroExitAndDoesNotClaimSuccess()
    {
        var reader = new Reader(new([new("deal", "Activo", ["contact"])], false, HubSpotFailure.Forbidden));
        var output = new StringWriter();

        var exitCode = await new ReadOnlyPreview(reader).RunAsync(output, default);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("incompleta", output.ToString());
        Assert.Contains("permisos", output.ToString());
        Assert.DoesNotContain("Lectura completa", output.ToString());
    }

    [Fact]
    public async Task MultipleActiveDealsForOneContact_AreReportedAsConflict()
    {
        var reader = new Reader(new([new("a", "Activo", ["c"]), new("b", "Activo", ["c"])], true));
        var output = new StringWriter();

        await new ReadOnlyPreview(reader).RunAsync(output, default);

        Assert.Contains("Negocios activos en conflicto dentro del pipeline: 2", output.ToString());
        Assert.Contains("no incluye negocios archivados ni activos de otros pipelines", output.ToString());
    }

    [Fact]
    public async Task IncompleteRead_DoesNotClaimUniqueActiveStatus()
    {
        var reader = new Reader(new([new("a", "Activo", ["c"])], false, HubSpotFailure.Network));
        var output = new StringWriter();

        await new ReadOnlyPreview(reader).RunAsync(output, default);

        Assert.DoesNotContain("Negocios activos en conflicto dentro del pipeline:", output.ToString());
    }

    [Fact]
    public async Task ArchivedAssociationFailure_ExplainsStageWithoutIdentifiers()
    {
        var reader = new Reader(new([], false, HubSpotFailure.Forbidden, HubSpotReadStage.Associations, true));
        var output = new StringWriter();

        await new ReadOnlyPreview(reader).RunAsync(output, default);

        Assert.Contains("asociaciones de un negocio archivado", output.ToString());
        Assert.Contains("permisos", output.ToString());
    }

    [Fact]
    public async Task JsonPreview_ContainsOnlyAggregatesAndConfiguration()
    {
        var reader = new Reader(new([new("deal-private", "Activo", ["contact-private"])], true));
        var output = new StringWriter();

        var exitCode = await new ReadOnlyPreview(reader).RunJsonAsync(output, "Development", "default", default);

        Assert.Equal(0, exitCode);
        using var document = System.Text.Json.JsonDocument.Parse(output.ToString());
        Assert.True(document.RootElement.GetProperty("isComplete").GetBoolean());
        Assert.Equal(1, document.RootElement.GetProperty("total").GetInt32());
        Assert.Equal("default", document.RootElement.GetProperty("pipelineId").GetString());
        Assert.DoesNotContain("deal-private", output.ToString());
        Assert.DoesNotContain("contact-private", output.ToString());
    }

    private sealed class Reader(HubSpotReadResult result) : IDealReader
    {
        public Task<HubSpotReadResult> ReadAsync(string executionId, CancellationToken cancellationToken) => Task.FromResult(result);
    }
}

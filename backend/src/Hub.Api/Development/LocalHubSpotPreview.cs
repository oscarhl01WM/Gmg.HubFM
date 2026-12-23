using Hub.Api.Sync;
using Hub.Business.Sync.HubSpot;

namespace Hub.Api.Development;

/// <summary>Consulta HubSpot directamente sin persistir registros.</summary>
public sealed class LocalHubSpotPreview(IHttpClientFactory clients, IConfiguration configuration) : ILocalPreviewProcess
{
    public async Task<LocalPreviewReport> RunAsync(CancellationToken cancellationToken)
    {
        var pipeline = HubSpotPipelineId.Require(configuration["HubSpot:PipelineId"]);
        if (string.IsNullOrWhiteSpace(configuration["HubSpot:ServiceKey"]))
            throw new InvalidOperationException("La lectura de HubSpot no está configurada.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        var reader = new HubSpotReader(new HubSpotHttpSource(clients.CreateClient("HubSpotSync"), pipeline));
        using var output = new StringWriter();
        var exitCode = await new ReadOnlyPreview(reader).RunJsonAsync(output, "Development", pipeline, timeout.Token);
        return LocalPreviewReport.Parse(output.ToString(), exitCode);
    }
}

using Hub.Business.Sync;
using Hub.Business.Sync.HubSpot;

namespace Hub.Api.Sync;

/// <summary>Adapta el cliente CRM al caso de uso sin acceder a la base de datos.</summary>
public sealed class HubSpotSyncSource(IHttpClientFactory clients, IConfiguration configuration) : ILocalSyncBatchProcess
{
    public bool IsAvailable => HubSpotPipelineId.IsValid(configuration["HubSpot:PipelineId"]) &&
        !string.IsNullOrWhiteSpace(configuration["HubSpot:ServiceKey"]);

    public async Task<LocalSyncBatch> ReadAsync(CancellationToken cancellationToken)
    {
        if (!IsAvailable) throw new InvalidOperationException("La sincronización de HubSpot no está configurada.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(30));
        var source = new HubSpotHttpSource(clients.CreateClient("HubSpotSync"), configuration["HubSpot:PipelineId"]!);
        return await new SyncCandidateBatchReader(new HubSpotReader(source), new HubSpotEligibilityFilter()).ReadAsync(timeout.Token);
    }
}

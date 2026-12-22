using Hub.SyncWorker.HubSpot;
using System.Text.Json;

namespace Hub.SyncWorker.Preview;

public sealed record PreviewReport(bool IsComplete, string Environment, string PipelineId, int Total, int Archived,
    int Active, int Historical, int UnknownState, int NoContact, int OneContact, int MultipleContacts,
    int? ActiveConflicts, string? Failure, string? FailureStage, bool? FailureArchived);

/// <summary>Resume únicamente la lectura; no crea ni actualiza estudiantes.</summary>
public sealed class ReadOnlyPreview(IDealReader reader)
{
    public async Task<int> RunAsync(TextWriter output, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(output);
        var result = await reader.ReadAsync(Guid.NewGuid().ToString("N"), cancellationToken);
        await output.WriteLineAsync(result.IsComplete ? "Lectura completa de HubSpot." : "Lectura incompleta de HubSpot.");
        if (!result.IsComplete)
        {
            await output.WriteLineAsync(DescribeFailure(result.Failure));
            if (result.FailureStage == HubSpotReadStage.Associations)
                await output.WriteLineAsync(result.FailureArchived == true
                    ? "Falló la lectura de asociaciones de un negocio archivado."
                    : "Falló la lectura de asociaciones de un negocio no archivado.");
            else if (result.FailureStage == HubSpotReadStage.ArchivedDeals)
                await output.WriteLineAsync("Falló la lectura de negocios archivados.");
            else if (result.FailureStage == HubSpotReadStage.NonArchivedDeals)
                await output.WriteLineAsync("Falló la lectura de negocios no archivados.");
            await output.WriteLineAsync("Los conteos siguientes solo incluyen negocios leídos hasta el fallo.");
        }

        var report = BuildReport(result, "", "");
        await output.WriteLineAsync($"Negocios encontrados: {report.Total}");
        await output.WriteLineAsync("Los negocios archivados no se consultan.");
        await output.WriteLineAsync($"Activos: {report.Active}");
        await output.WriteLineAsync($"Históricos: {report.Historical}");
        await output.WriteLineAsync($"Estado desconocido o vacío: {report.UnknownState}");
        await output.WriteLineAsync($"Sin contacto: {report.NoContact}");
        await output.WriteLineAsync($"Con un contacto: {report.OneContact}");
        await output.WriteLineAsync($"Con varios contactos: {report.MultipleContacts}");

        if (report.ActiveConflicts is not null)
        {
            await output.WriteLineAsync($"Negocios activos en conflicto dentro del pipeline: {report.ActiveConflicts}");
            await output.WriteLineAsync("La revisión no incluye negocios archivados ni activos de otros pipelines.");
        }
        else if (result.IsComplete)
        {
            await output.WriteLineAsync("No es posible comprobar todos los conflictos de activos por estados o asociaciones ambiguas.");
        }

        await output.WriteLineAsync("Solo lectura: no se crearon ni actualizaron estudiantes o registros de HubSpot.");
        return result.IsComplete ? 0 : 2;
    }

    public async Task<int> RunJsonAsync(TextWriter output, string environment, string pipelineId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(output);
        var result = await reader.ReadAsync(Guid.NewGuid().ToString("N"), cancellationToken);
        var report = BuildReport(result, environment, pipelineId);
        await output.WriteLineAsync(JsonSerializer.Serialize(report, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        return result.IsComplete ? 0 : 2;
    }

    private static PreviewReport BuildReport(HubSpotReadResult result, string environment, string pipelineId)
    {
        var deals = result.Deals;
        int? conflicts = null;
        if (result.IsComplete && deals.All(deal => deal.ContactIds.Count <= 1 &&
            deal.State is "Activo" or "Egresado" or "Excluido" or "Retiro voluntario"))
            conflicts = deals.Where(deal => deal.State == "Activo" && deal.ContactIds.Count == 1)
                .GroupBy(deal => deal.ContactIds[0], StringComparer.Ordinal)
                .Where(group => group.Count() > 1).Sum(group => group.Count());

        return new PreviewReport(result.IsComplete, environment, pipelineId, deals.Count,
            deals.Count(deal => deal.Archived), deals.Count(deal => deal.State == "Activo"),
            deals.Count(deal => deal.State is "Egresado" or "Excluido" or "Retiro voluntario"),
            deals.Count(deal => deal.State is not ("Activo" or "Egresado" or "Excluido" or "Retiro voluntario")),
            deals.Count(deal => deal.ContactIds.Count == 0), deals.Count(deal => deal.ContactIds.Count == 1),
            deals.Count(deal => deal.ContactIds.Count > 1), conflicts, result.Failure?.ToString(),
            result.FailureStage?.ToString(), result.FailureArchived);
    }

    private static string DescribeFailure(HubSpotFailure? failure) => failure switch
    {
        HubSpotFailure.Unauthorized => "HubSpot rechazó la credencial; revisa la service key.",
        HubSpotFailure.Forbidden => "HubSpot rechazó el acceso; revisa los permisos de lectura.",
        HubSpotFailure.SearchLimit => "La búsqueda alcanzó el límite de HubSpot; no se puede asegurar que estén todos los negocios.",
        HubSpotFailure.InvalidResponse => "No fue posible comprobar todos los datos o páginas recibidos.",
        HubSpotFailure.Network => "No fue posible conectar con HubSpot.",
        HubSpotFailure.RateLimited => "HubSpot limitó las solicitudes; vuelve a intentarlo más tarde.",
        _ => "HubSpot no está disponible o no fue posible completar la lectura."
    };
}

using Hub.SyncWorker.HubSpot;

namespace Hub.SyncWorker.Preview;

/// <summary>Restringe la ejecución local al comando de solo lectura.</summary>
public static class PreviewEntryPoint
{
    public static async Task<int> RunAsync(string[] args, Func<string?> loadPipeline, Func<string?> loadSecret,
        Func<string, string, bool, Task<int>> runPreview, TextWriter error, Func<string, string, Task<int>>? runSync = null)
    {
        if (args.Length != 1 || (args[0] is not ("--preview" or "--preview-json") && !(args[0] == "--sync-json" && runSync is not null)))
        {
            await error.WriteLineAsync("Uso local: dotnet run --project src/Hub.SyncWorker -- --preview");
            return 2;
        }

        try
        {
            var pipelineId = loadPipeline();
            if (!HubSpotPipelineId.IsValid(pipelineId))
            {
                await error.WriteLineAsync("Configura HubSpot:PipelineId para el ambiente actual.");
                return 2;
            }

            var serviceKey = loadSecret();
            if (string.IsNullOrWhiteSpace(serviceKey))
            {
                await error.WriteLineAsync("Configura HubSpot:ServiceKey en User Secrets del proyecto worker.");
                return 2;
            }

            return args[0] == "--sync-json" ? await runSync!(serviceKey, pipelineId!) :
                await runPreview(serviceKey, pipelineId!, args[0] == "--preview-json");
        }
        catch (Exception)
        {
            // No incluir valores de configuración, respuestas ni trazas en la salida.
            await error.WriteLineAsync("No fue posible iniciar la prueba local. Revisa la configuración del worker.");
            return 2;
        }
    }
}

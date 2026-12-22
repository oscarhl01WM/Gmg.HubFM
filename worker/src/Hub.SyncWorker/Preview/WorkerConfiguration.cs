using Microsoft.Extensions.Configuration;

namespace Hub.SyncWorker.Preview;

/// <summary>Lee el pipeline no secreto desde la configuración del ambiente solicitado.</summary>
public static class WorkerConfiguration
{
    public static string? ReadPipelineId(string basePath, string? environment)
    {
        var name = string.IsNullOrEmpty(environment) ? "Development" : environment;
        if (!name.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_'))
            throw new ArgumentException("Ambiente no válido.", nameof(environment));

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{name}.json", optional: true)
            .Build();
        return configuration["HubSpot:PipelineId"];
    }
}

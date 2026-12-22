using System.Net.Http.Headers;
using Hub.SyncWorker.HubSpot;
using Hub.SyncWorker.Preview;
using Hub.SyncWorker.Sync;
using Microsoft.Extensions.Configuration;

namespace Hub.SyncWorker;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT");
        return await PreviewEntryPoint.RunAsync(args,
            () => WorkerConfiguration.ReadPipelineId(AppContext.BaseDirectory, environment),
            () => new ConfigurationBuilder().AddUserSecrets(typeof(Program).Assembly, optional: true).Build()["HubSpot:ServiceKey"],
            (serviceKey, pipelineId, json) => RunPreviewAsync(serviceKey, pipelineId, environment, json), Console.Error,
            (serviceKey, pipelineId) => RunSyncBatchAsync(serviceKey, pipelineId));
    }

    private static async Task<int> RunPreviewAsync(string serviceKey, string pipelineId, string? environment, bool json)
    {
        using var handler = new HttpClientHandler { AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", serviceKey);
        var environmentName = string.IsNullOrEmpty(environment) ? "Development" : environment;
        var reader = new HubSpotReader(new HubSpotHttpSource(client, pipelineId));
        var preview = new ReadOnlyPreview(reader);
        if (json) return await preview.RunJsonAsync(Console.Out, environmentName, pipelineId, CancellationToken.None);
        Console.WriteLine($"Ambiente: {environmentName}");
        Console.WriteLine($"Pipeline configurado: {pipelineId}");
        return await preview.RunAsync(Console.Out, CancellationToken.None);
    }

    private static async Task<int> RunSyncBatchAsync(string serviceKey, string pipelineId)
    {
        using var handler = new HttpClientHandler { AllowAutoRedirect = false };
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.hubapi.com/") };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", serviceKey);
        var reader = new HubSpotReader(new HubSpotHttpSource(client, pipelineId));
        return await new SyncBatchWriter(reader, new HubSpotEligibilityFilter()).WriteAsync(Console.Out, CancellationToken.None);
    }
}

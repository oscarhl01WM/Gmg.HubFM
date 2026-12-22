using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Hub.Api.Students;

public sealed record LocalSyncItem(string DealId, string? ContactId, bool Eligible);
public sealed record LocalSyncBatch(bool IsComplete, IReadOnlyList<LocalSyncItem> Items);

public interface ILocalSyncBatchProcess
{
    bool IsAvailable { get; }
    Task<LocalSyncBatch> ReadAsync(CancellationToken cancellationToken);
}

/// <summary>Usa un proceso hijo local y transmite identificadores solo por su salida privada.</summary>
public sealed class LocalSyncBatchProcess(IWebHostEnvironment environment) : ILocalSyncBatchProcess
{
    private const int MaxOutput = 32 * 1024 * 1024;
    private string WorkerRoot => Path.GetFullPath(Path.Combine(environment.ContentRootPath, "..", "..", "..", "worker"));
    private string WorkerDll => Path.Combine(WorkerRoot, "src", "Hub.SyncWorker", "bin", "Debug", "net10.0", "Hub.SyncWorker.dll");
    public bool IsAvailable => File.Exists(WorkerDll);

    public async Task<LocalSyncBatch> ReadAsync(CancellationToken cancellationToken)
    {
        if (!IsAvailable) throw new InvalidOperationException("Worker local no disponible.");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = WorkerRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add(WorkerDll);
        start.ArgumentList.Add("--sync-json");
        start.Environment["DOTNET_ENVIRONMENT"] = "Development";
        using var process = new Process { StartInfo = start };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(30));
        try
        {
            if (!process.Start()) throw new InvalidOperationException("No se pudo iniciar el worker.");
            var stdout = ReadBoundedAsync(process.StandardOutput, MaxOutput, timeout);
            var stderr = ReadBoundedAsync(process.StandardError, 8192, timeout);
            await Task.WhenAll(process.WaitForExitAsync(timeout.Token), stdout, stderr);
            return Parse(await stdout, process.ExitCode);
        }
        finally
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
        }
    }

    public static LocalSyncBatch Parse(string json, int exitCode)
    {
        try
        {
            var batch = JsonSerializer.Deserialize<LocalSyncBatch>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            if (batch is null || batch.Items is null || (batch.IsComplete ? exitCode != 0 : exitCode != 2) ||
                (!batch.IsComplete && batch.Items.Count != 0) ||
                batch.Items.Any(x => x is null || string.IsNullOrWhiteSpace(x.DealId) ||
                    (x.Eligible && string.IsNullOrWhiteSpace(x.ContactId)) || (!x.Eligible && x.ContactId is not null)) ||
                batch.Items.Select(x => x.DealId).Distinct(StringComparer.Ordinal).Count() != batch.Items.Count)
                throw new InvalidOperationException("La lectura del worker no es válida.");
            return batch;
        }
        catch (JsonException) { throw new InvalidOperationException("La lectura del worker no es válida."); }
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, int limit, CancellationTokenSource cancellation)
    {
        var buffer = new char[4096];
        var result = new StringBuilder();
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), cancellation.Token)) > 0)
        {
            if (result.Length + count > limit)
            {
                cancellation.Cancel();
                throw new InvalidOperationException("La salida del worker excede el límite local.");
            }
            result.Append(buffer, 0, count);
        }
        return result.ToString();
    }
}

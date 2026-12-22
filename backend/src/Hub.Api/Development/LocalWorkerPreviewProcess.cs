using System.Diagnostics;
using System.Text;

namespace Hub.Api.Development;

/// <summary>Ejecuta el worker compilado solo para la lectura local de desarrollo.</summary>
public sealed class LocalWorkerPreviewProcess(IWebHostEnvironment environment) : ILocalPreviewProcess
{
    private const int MaxOutput = 8192;

    public async Task<LocalPreviewReport> RunAsync(CancellationToken cancellationToken)
    {
        var start = CreateStartInfo(environment.ContentRootPath);
        if (!File.Exists(start.ArgumentList[0])) throw new InvalidOperationException("Worker local no disponible.");
        using var process = new Process { StartInfo = start };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        try
        {
            if (!process.Start()) throw new InvalidOperationException("No se pudo iniciar el worker local.");
            var stdout = ReadBoundedAsync(process.StandardOutput, timeout);
            var stderr = ReadBoundedAsync(process.StandardError, timeout);
            await Task.WhenAll(process.WaitForExitAsync(timeout.Token), stdout, stderr);
            return LocalPreviewReport.Parse(await stdout, process.ExitCode);
        }
        finally
        {
            try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) { }
        }
    }

    public static ProcessStartInfo CreateStartInfo(string contentRootPath)
    {
        var root = Path.GetFullPath(Path.Combine(contentRootPath, "..", "..", "..", "worker"));
        var dll = Path.Combine(root, "src", "Hub.SyncWorker", "bin", "Debug", "net10.0", "Hub.SyncWorker.dll");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        start.ArgumentList.Add(dll);
        start.ArgumentList.Add("--preview-json");
        start.Environment["DOTNET_ENVIRONMENT"] = "Development";
        return start;
    }

    private static async Task<string> ReadBoundedAsync(StreamReader reader, CancellationTokenSource cancellation)
    {
        var buffer = new char[1024];
        var result = new StringBuilder();
        int count;
        while ((count = await reader.ReadAsync(buffer.AsMemory(), cancellation.Token)) > 0)
        {
            if (result.Length + count > MaxOutput)
            {
                cancellation.Cancel();
                throw new InvalidOperationException("La salida del worker excede el límite local.");
            }
            result.Append(buffer, 0, count);
        }
        return result.ToString();
    }
}

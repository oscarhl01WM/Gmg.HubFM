using System.Net;

namespace Hub.SyncWorker;

public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length != 0 || !WorkerSettings.TryRead(Environment.GetEnvironmentVariable, out var settings))
        {
            Console.Error.WriteLine("Configura la URL HTTPS, el origen permitido y las credenciales del worker.");
            return 1;
        }

        using var handler = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = true, CookieContainer = new CookieContainer() };
        using var client = new HttpClient(handler) { BaseAddress = settings!.ApiUrl, Timeout = TimeSpan.FromSeconds(30) };
        return await new WorkerRunner(client, settings, Console.Out, Console.Error).RunAsync(CancellationToken.None);
    }
}

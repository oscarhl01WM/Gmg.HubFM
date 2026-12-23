using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Hub.SyncWorker;

/// <summary>Solicita una sincronización a la API usando una sesión temporal del Hub.</summary>
public sealed class WorkerRunner(HttpClient client, WorkerSettings settings, TextWriter output, TextWriter error)
{
    private const string SessionPath = "/api/v1/auth/session";
    private const string SynchronizationPath = "/api/v1/student-synchronizations";

    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var signedIn = false;
        var starting = false;
        try
        {
            using var login = new HttpRequestMessage(HttpMethod.Post, SessionPath);
            login.Headers.Add("Origin", settings.Origin);
            login.Content = JsonContent.Create(new { email = settings.Email, password = settings.Password });
            using var loginResponse = await client.SendAsync(login, cancellationToken);
            if (!loginResponse.IsSuccessStatusCode)
            {
                await error.WriteLineAsync("No fue posible iniciar sesión en el Hub.");
                return 1;
            }
            signedIn = true;
            var session = await loginResponse.Content.ReadFromJsonAsync<SessionResponse>(cancellationToken);
            if (session is null || session.Role != "SuperAdmin" || session.MustChangePassword != false)
            {
                await error.WriteLineAsync("La cuenta del worker requiere el rol Super admin y una contraseña vigente.");
                return 1;
            }

            using var start = new HttpRequestMessage(HttpMethod.Post, SynchronizationPath);
            start.Headers.Add("Origin", settings.Origin);
            starting = true;
            using var response = await client.SendAsync(start, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Accepted)
            {
                // El identificador es opcional: la aceptación ya ocurrió aunque el cuerpo no pueda leerse.
                string? id = null;
                try
                {
                    var accepted = await response.Content.ReadFromJsonAsync<StartResponse>(cancellationToken);
                    if (Guid.TryParse(accepted?.ExecutionId, out var parsed)) id = parsed.ToString();
                }
                catch (JsonException) { }
                catch (HttpRequestException) { }
                catch (IOException) { }
                catch (OperationCanceledException) { }
                await output.WriteLineAsync(id is null ? "Sincronización aceptada; consulta su estado en el Hub." :
                    $"Sincronización aceptada: {id}. Consulta su estado en el Hub.");
                return 0;
            }

            await error.WriteLineAsync(response.StatusCode == HttpStatusCode.Conflict
                ? "Ya hay una sincronización en curso."
                : "La API rechazó o no pudo iniciar la sincronización.");
            return 1;
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or JsonException or OperationCanceledException)
        {
            await error.WriteLineAsync(starting
                ? "No se pudo confirmar el inicio. Consulta el estado en el Hub antes de volver a intentar."
                : "No fue posible iniciar sesión en el Hub.");
            return 1;
        }
        finally
        {
            if (signedIn)
            {
                try
                {
                    using var logout = new HttpRequestMessage(HttpMethod.Delete, SessionPath);
                    logout.Headers.Add("Origin", settings.Origin);
                    using var response = await client.SendAsync(logout, CancellationToken.None);
                    if (!response.IsSuccessStatusCode)
                        await error.WriteLineAsync("No fue posible cerrar la sesión del worker.");
                }
                catch (Exception exception) when (exception is HttpRequestException or IOException or OperationCanceledException)
                {
                    await error.WriteLineAsync("No fue posible cerrar la sesión del worker.");
                }
            }
        }
    }

    private sealed record SessionResponse(string? Role, bool? MustChangePassword);
    private sealed record StartResponse(string? ExecutionId);
}

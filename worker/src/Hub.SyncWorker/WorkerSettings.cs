namespace Hub.SyncWorker;

/// <summary>Lee la configuración del proceso sin exponer sus credenciales.</summary>
public sealed class WorkerSettings
{
    private WorkerSettings(Uri apiUrl, string origin, string email, string password)
    {
        ApiUrl = apiUrl;
        Origin = origin;
        Email = email;
        Password = password;
    }

    public Uri ApiUrl { get; }
    public string Origin { get; }
    public string Email { get; }
    public string Password { get; }

    public static bool TryRead(Func<string, string?> get, out WorkerSettings? settings)
    {
        ArgumentNullException.ThrowIfNull(get);
        settings = null;
        var url = get("HUB_WORKER_API_URL");
        var origin = get("HUB_WORKER_ORIGIN");
        var email = get("HUB_WORKER_EMAIL");
        var password = get("HUB_WORKER_PASSWORD");
        if (!TryHttpsAuthority(url, out var apiUrl) || !TryHttpsAuthority(origin, out var originUri) ||
            !string.Equals(origin, originUri!.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password)) return false;
        settings = new WorkerSettings(apiUrl!, origin!, email, password);
        return true;
    }

    private static bool TryHttpsAuthority(string? value, out Uri? uri)
    {
        uri = null;
        if (string.IsNullOrWhiteSpace(value) || value != value.Trim() || value.Any(char.IsControl) ||
            !Uri.TryCreate(value, UriKind.Absolute, out var candidate) || candidate.Scheme != Uri.UriSchemeHttps ||
            !string.IsNullOrEmpty(candidate.UserInfo) || candidate.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(candidate.Query) || !string.IsNullOrEmpty(candidate.Fragment)) return false;
        uri = candidate;
        return true;
    }
}

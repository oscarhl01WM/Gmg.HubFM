using System.Net;

namespace Hub.Api.Development;

/// <summary>Restringe la lectura de desarrollo a solicitudes locales del frontend permitido.</summary>
public static class LocalPreviewAccess
{
    public static bool IsAllowed(bool isDevelopment, IPAddress? remote, string host, string origin,
        string marker, IReadOnlyCollection<string> allowedOrigins)
    {
        if (!isDevelopment || remote is null || marker != "1" || !IsLoopback(remote) || !IsLocalHost(host) ||
            !allowedOrigins.Contains(origin, StringComparer.Ordinal) || !Uri.TryCreate(origin, UriKind.Absolute, out var uri))
            return false;
        return uri.Scheme is "http" or "https" && IsLocalHost(uri.Host) &&
            uri.UserInfo.Length == 0 && uri.AbsolutePath == "/" && uri.Query.Length == 0 && uri.Fragment.Length == 0;
    }

    private static bool IsLoopback(IPAddress address) => IPAddress.IsLoopback(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);

    private static bool IsLocalHost(string host) =>
        string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
        (IPAddress.TryParse(host.Trim('[', ']'), out var address) && IsLoopback(address));
}

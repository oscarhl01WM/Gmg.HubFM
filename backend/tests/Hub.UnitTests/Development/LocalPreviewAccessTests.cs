using System.Net;
using Hub.Api.Development;
using Xunit;

namespace Hub.UnitTests.Development;

public sealed class LocalPreviewAccessTests
{
    private static readonly string[] AllowedOrigins = ["http://localhost:3000"];

    [Fact]
    public void LocalDevelopmentRequestWithAllowedOrigin_IsAccepted()
    {
        Assert.True(LocalPreviewAccess.IsAllowed(true, IPAddress.Loopback, "localhost", "http://localhost:3000", "1", AllowedOrigins));
    }

    [Theory]
    [InlineData(false, "127.0.0.1", "localhost", "http://localhost:3000", "1")]
    [InlineData(true, "192.0.2.1", "localhost", "http://localhost:3000", "1")]
    [InlineData(true, "127.0.0.1", "example.test", "http://localhost:3000", "1")]
    [InlineData(true, "127.0.0.1", "localhost", "https://example.test", "1")]
    [InlineData(true, "127.0.0.1", "localhost", "", "1")]
    [InlineData(true, "127.0.0.1", "localhost", "http://localhost:3000", "")]
    public void RequestsOutsideDevelopmentBoundary_AreRejected(bool isDevelopment, string remote, string host, string origin, string marker)
    {
        Assert.False(LocalPreviewAccess.IsAllowed(isDevelopment, IPAddress.Parse(remote), host, origin, marker, AllowedOrigins));
    }

    [Fact]
    public void AllowedOrigins_CannotAuthorizeRemoteBrowserOrigin()
    {
        Assert.False(LocalPreviewAccess.IsAllowed(true, IPAddress.Loopback, "localhost", "https://example.test", "1", ["https://example.test"]));
    }
}

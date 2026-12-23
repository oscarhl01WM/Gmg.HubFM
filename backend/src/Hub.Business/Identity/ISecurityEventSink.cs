using Hub.Models.Identity;

namespace Hub.Business.Identity;

public interface ISecurityEventSink
{
    Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken);
}

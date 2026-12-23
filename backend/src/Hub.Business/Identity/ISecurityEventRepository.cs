using Hub.Models.Identity;

namespace Hub.Business.Identity;

public interface ISecurityEventRepository
{
    Task AppendAsync(SecurityEvent securityEvent, CancellationToken cancellationToken);
}

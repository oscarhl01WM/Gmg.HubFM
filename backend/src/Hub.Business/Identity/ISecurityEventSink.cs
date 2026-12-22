using Hub.Models.Identity;

namespace Hub.Business.Identity;

public interface ISecurityEventSink
{
    void Write(SecurityEvent securityEvent);
}

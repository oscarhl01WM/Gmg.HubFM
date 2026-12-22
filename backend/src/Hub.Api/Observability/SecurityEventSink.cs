using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Api.Observability;

public sealed class SecurityEventSink(ILogger<SecurityEventSink> logger) : ISecurityEventSink
{
    public void Write(SecurityEvent securityEvent)
    {
        ArgumentNullException.ThrowIfNull(securityEvent);

        logger.LogInformation(
            "Evento de seguridad: actor {ActorId}, acción {Action}, resultado {Outcome}, fecha {OccurredAtUtc}",
            securityEvent.ActorId,
            securityEvent.Action,
            securityEvent.Outcome,
            securityEvent.OccurredAt.ToUniversalTime());
    }
}

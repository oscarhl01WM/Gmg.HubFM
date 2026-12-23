using Hub.Business.Identity;
using Hub.Models.Identity;

namespace Hub.Api.Observability;

public sealed class SecurityEventSink : ISecurityEventSink
{
    private readonly ISecurityEventRepository _repository;
    private readonly ILogger<SecurityEventSink> _logger;

    public SecurityEventSink(ISecurityEventRepository repository, ILogger<SecurityEventSink> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task WriteAsync(SecurityEvent securityEvent, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(securityEvent);
        await _repository.AppendAsync(securityEvent, cancellationToken);
        _logger.LogInformation("Evento de seguridad {SecurityEventId}, acción {Action}, resultado {Outcome}",
            securityEvent.Id, securityEvent.Action, securityEvent.Outcome);
    }
}

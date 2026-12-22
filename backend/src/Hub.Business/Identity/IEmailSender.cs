namespace Hub.Business.Identity;

public enum EmailDeliveryOutcome
{
    Unspecified,
    AcceptedByService,
    NotConfigured,
    Failed,
}

public interface IEmailSender
{
    Task<EmailDeliveryOutcome> SendPasswordLinkAsync(
        string recipient,
        Uri passwordLink,
        CancellationToken cancellationToken);
}

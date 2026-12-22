namespace Hub.Models.Students;

/// <summary>Identidad lógica asociada a un negocio; no define el esquema físico.</summary>
public sealed class StudentIdentity
{
    public StudentIdentity(string hubspotDealId, string hubspotContactId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hubspotDealId);
        ArgumentException.ThrowIfNullOrWhiteSpace(hubspotContactId);
        HubspotDealId = hubspotDealId;
        HubspotContactId = hubspotContactId;
    }

    public string HubspotDealId { get; }
    public string HubspotContactId { get; }
}

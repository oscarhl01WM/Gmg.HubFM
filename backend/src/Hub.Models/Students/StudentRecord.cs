namespace Hub.Models.Students;

/// <summary>Identidad local estable; no almacena datos de perfil de HubSpot.</summary>
public sealed class StudentRecord
{
    private StudentRecord() { }

    public StudentRecord(Guid id, string hubspotDealId, string hubspotContactId)
    {
        if (id == Guid.Empty) throw new ArgumentException("El identificador local es obligatorio.", nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(hubspotDealId);
        ArgumentException.ThrowIfNullOrWhiteSpace(hubspotContactId);
        Id = id;
        HubspotDealId = hubspotDealId;
        HubspotContactId = hubspotContactId;
    }

    public Guid Id { get; private set; }
    public string HubspotDealId { get; private set; } = null!;
    public string HubspotContactId { get; private set; } = null!;

    public bool ChangeContact(string contactId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(contactId);
        if (string.Equals(HubspotContactId, contactId, StringComparison.Ordinal)) return false;
        HubspotContactId = contactId;
        return true;
    }
}

namespace Hub.Models.ActivityTypes;

/// <summary>Reserva global del nombre interno de una propiedad especial vinculada a HubSpot.</summary>
public sealed class RemotePropertyReservation
{
    private RemotePropertyReservation() { }

    public RemotePropertyReservation(Guid activityTypeId, string internalName)
    {
        if (activityTypeId == Guid.Empty)
            throw new ArgumentException("El identificador del tipo de actividad es obligatorio.", nameof(activityTypeId));

        ActivityTypeId = activityTypeId;
        InternalName = internalName;
        NormalizedInternalName = ActivityType.NormalizeName(internalName);
    }

    public Guid ActivityTypeId { get; private set; }
    public string InternalName { get; private set; } = null!;
    public string NormalizedInternalName { get; private set; } = null!;
}

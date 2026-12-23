using System.ComponentModel.DataAnnotations;
using Hub.Models.ActivityTypes;

namespace Hub.Business.ActivityTypes;

/// <summary>Entrada para configurar un tipo desde una propiedad de negocio de HubSpot.</summary>
public sealed class CreateActivityTypeRequest
{
    [Required]
    public string? InternalName { get; init; }

    public IReadOnlyList<CreateSpecialPropertyRequest> SpecialProperties { get; init; } = [];
}

/// <summary>Los metadatos remotos son consultados nuevamente por el servidor.</summary>
public sealed class CreateSpecialPropertyRequest
{
    [Required]
    public bool? IsLocal { get; init; }

    [Required]
    public bool? IsRequiredForCompletion { get; init; }

    public string? InternalName { get; init; }
    public string? Name { get; init; }
    public string? PropertyType { get; init; }
}

public sealed record HubSpotPropertyMetadata(
    string InternalName,
    string Name,
    string PropertyType,
    IReadOnlyList<ActivityOption>? Options);

public enum PropertyLookupStatus { Found, NotFound, Unsupported, InvalidResponse, Unavailable, InvalidInput }

public sealed record PropertyLookupResult(PropertyLookupStatus Status, HubSpotPropertyMetadata? Property);

/// <summary>Puerto de lectura de definiciones CRM verificadas; no permite escrituras en HubSpot.</summary>
public interface IActivityTypePropertyReader
{
    Task<PropertyLookupResult> FindAsync(string internalName, CancellationToken cancellationToken);
}

public enum ActivityTypeWriteResult { Saved, DuplicateType, DuplicateRemoteProperty, VersionConflict }

/// <summary>La creación debe guardar la configuración y las reservas en una sola transacción.</summary>
public interface IActivityTypeRepository
{
    Task<IReadOnlyList<ActivityType>> ListAsync(CancellationToken cancellationToken);
    Task<ActivityType?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<ActivityTypeWriteResult> CreateAsync(ActivityType activityType,
        IReadOnlyList<string> remotePropertyInternalNames, CancellationToken cancellationToken);
    Task<ActivityTypeWriteResult> UpdateAsync(ActivityType activityType, byte[] expectedVersion,
        CancellationToken cancellationToken);
}

using Hub.Models.ActivityTypes;

namespace Hub.Business.ActivityTypes;

public enum ActivityTypeCreateStatus
{
    Created, InvalidInput, NotFound, Unsupported, InvalidResponse, Unavailable,
    DuplicateType, DuplicateRemoteProperty, Conflict
}

public sealed record ActivityTypeCreateResult(ActivityTypeCreateStatus Status, ActivityType? ActivityType = null);

/// <summary>Crea tipos usando metadatos nuevamente verificados y reservas remotas.</summary>
public sealed class CreateActivityTypeService(IActivityTypePropertyReader reader, IActivityTypeRepository repository)
{
    public async Task<PropertyLookupResult> FindPropertyAsync(string? internalName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(internalName) || internalName.Trim().Length > ActivityType.MaxNormalizedNameLength)
            return new(PropertyLookupStatus.InvalidInput, null);
        var result = await reader.FindAsync(internalName.Trim(), cancellationToken);
        if (result.Status != PropertyLookupStatus.Found) return new(result.Status, null);
        var property = result.Property;
        if (property is null || string.IsNullOrWhiteSpace(property.Name) || string.IsNullOrWhiteSpace(property.InternalName))
            return new(PropertyLookupStatus.InvalidResponse, null);
        if (property.Name.Trim().ToUpperInvariant().Length > ActivityType.MaxNormalizedNameLength ||
            property.InternalName.Trim().ToUpperInvariant().Length > ActivityType.MaxNormalizedNameLength)
            return new(PropertyLookupStatus.InvalidResponse, null);
        if (!ActivityType.IsSupportedPropertyType(property.PropertyType)) return new(PropertyLookupStatus.Unsupported, null);
        return result;
    }

    public async Task<ActivityTypeCreateResult> CreateAsync(CreateActivityTypeRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.SpecialProperties is null) return new(ActivityTypeCreateStatus.InvalidInput);
        foreach (var special in request.SpecialProperties)
        {
            if (special is null || special.IsLocal is null || special.IsRequiredForCompletion is null ||
                (special.IsLocal == true && (string.IsNullOrWhiteSpace(special.Name) || special.PropertyType is not ("text" or "textarea"))) ||
                (special.IsLocal == false && string.IsNullOrWhiteSpace(special.InternalName)))
                return new(ActivityTypeCreateStatus.InvalidInput);
        }
        var lookup = await FindPropertyAsync(request.InternalName, cancellationToken);
        if (lookup.Status != PropertyLookupStatus.Found)
            return new(MapLookupFailure(lookup.Status));

        var specialProperties = new List<SpecialProperty>();
        var reservations = new List<string>();
        var reservedKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var special in request.SpecialProperties)
        {
            var required = special.IsRequiredForCompletion!.Value;
            if (special.IsLocal == true)
            {
                specialProperties.Add(new SpecialProperty(Guid.NewGuid(), special.Name!, special.PropertyType!,
                    true, required, null, null));
                continue;
            }

            var remote = await FindPropertyAsync(special.InternalName, cancellationToken);
            if (remote.Status != PropertyLookupStatus.Found) return new(MapLookupFailure(remote.Status));
            var metadata = remote.Property!;
            if (metadata.PropertyType is "select" or "multiSelect" && metadata.Options is null)
                return new(ActivityTypeCreateStatus.InvalidResponse);
            if (!reservedKeys.Add(ActivityType.NormalizeName(metadata.InternalName)))
                return new(ActivityTypeCreateStatus.DuplicateRemoteProperty);
            reservations.Add(metadata.InternalName);
            specialProperties.Add(new SpecialProperty(Guid.NewGuid(), metadata.Name, metadata.PropertyType,
                false, required, metadata.InternalName, metadata.Options));
        }

        var property = lookup.Property!;
        var item = new ActivityType(Guid.NewGuid(), property.Name, property.InternalName, property.PropertyType, specialProperties);
        var saved = await repository.CreateAsync(item, reservations, cancellationToken);
        return saved switch
        {
            ActivityTypeWriteResult.Saved => new(ActivityTypeCreateStatus.Created, item),
            ActivityTypeWriteResult.DuplicateType => new(ActivityTypeCreateStatus.DuplicateType),
            ActivityTypeWriteResult.DuplicateRemoteProperty => new(ActivityTypeCreateStatus.DuplicateRemoteProperty),
            _ => new(ActivityTypeCreateStatus.Conflict)
        };
    }

    private static ActivityTypeCreateStatus MapLookupFailure(PropertyLookupStatus status) => status switch
    {
        PropertyLookupStatus.InvalidInput => ActivityTypeCreateStatus.InvalidInput,
        PropertyLookupStatus.NotFound => ActivityTypeCreateStatus.NotFound,
        PropertyLookupStatus.Unsupported => ActivityTypeCreateStatus.Unsupported,
        PropertyLookupStatus.Unavailable => ActivityTypeCreateStatus.Unavailable,
        _ => ActivityTypeCreateStatus.InvalidResponse
    };
}

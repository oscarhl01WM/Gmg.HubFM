using Hub.Business.ActivityTypes;
using Hub.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hub.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
[Route("api/v1/activity-types")]
public sealed class ActivityTypesController(CreateActivityTypeService create, ActivityTypeQueryService query) : ControllerBase
{
    [HttpGet("hubspot-properties/{internalName}")]
    [ProducesResponseType(typeof(HubSpotPropertyMetadata), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> FindProperty(string internalName, CancellationToken cancellationToken)
    {
        var result = await create.FindPropertyAsync(internalName, cancellationToken);
        return result.Status == PropertyLookupStatus.Found ? Ok(result.Property) : LookupError(result.Status);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ActivityTypeDetail), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Create([FromBody] CreateActivityTypeRequest request, CancellationToken cancellationToken)
    {
        var result = await create.CreateAsync(request, cancellationToken);
        if (result.Status != ActivityTypeCreateStatus.Created)
            return result.Status switch
            {
                ActivityTypeCreateStatus.DuplicateType => Conflict(new { code = "duplicate_type", message = "El tipo ya está en uso." }),
                ActivityTypeCreateStatus.DuplicateRemoteProperty => Conflict(new { code = "duplicate_property", message = "Una propiedad especial ya está en uso." }),
                ActivityTypeCreateStatus.Conflict => Conflict(new { code = "conflict", message = "Ocurrió un cambio simultáneo." }),
                ActivityTypeCreateStatus.InvalidInput => LookupError(PropertyLookupStatus.InvalidInput),
                ActivityTypeCreateStatus.NotFound => LookupError(PropertyLookupStatus.NotFound),
                ActivityTypeCreateStatus.Unsupported => LookupError(PropertyLookupStatus.Unsupported),
                ActivityTypeCreateStatus.Unavailable => LookupError(PropertyLookupStatus.Unavailable),
                _ => LookupError(PropertyLookupStatus.InvalidResponse)
            };

        var detail = await query.FindAsync(result.ActivityType!.Id, cancellationToken);
        return CreatedAtAction(nameof(FindById), new { id = result.ActivityType.Id }, detail);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ActivityTypeSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(CancellationToken cancellationToken) => Ok(await query.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ActivityTypeDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> FindById(Guid id, CancellationToken cancellationToken)
    {
        var result = await query.FindAsync(id, cancellationToken);
        return result is null ? NotFound(new { code = "not_found", message = "No se encontró el tipo." }) : Ok(result);
    }

    private IActionResult LookupError(PropertyLookupStatus status) => status switch
    {
        PropertyLookupStatus.InvalidInput => BadRequest(new { code = "invalid_input", message = "Revisa los datos proporcionados." }),
        PropertyLookupStatus.NotFound => NotFound(new { code = "property_not_found", message = "No se encontró la propiedad." }),
        PropertyLookupStatus.Unsupported => UnprocessableEntity(new { code = "unsupported_type", message = "El tipo de propiedad no está soportado." }),
        PropertyLookupStatus.Unavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, new { code = "hubspot_unavailable", message = "No se pudo consultar HubSpot." }),
        _ => StatusCode(StatusCodes.Status502BadGateway, new { code = "invalid_response", message = "La respuesta de HubSpot no es válida." })
    };
}

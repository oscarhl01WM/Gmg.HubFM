using System.Security.Claims;
using Hub.Business.Coverages;
using Hub.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hub.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.Coordination) + "," + nameof(UserRole.SuperAdmin))]
[Route("api/v1/coverages")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(StatusCodes.Status403Forbidden)]
public sealed class CoveragesController(ManageCoverageService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(CoveragePage<CoverageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List([FromQuery] string? view, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        if (!TryEnum(view, out CoverageView scope)) return BadRequest(new { message = "La vista indicada no es válida." });
        return ToAction(await service.ListAsync(actor, scope, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(CoverageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return ToAction(await service.GetAsync(actor, id, cancellationToken));
    }

    [HttpGet("{id:guid}/history")]
    [ProducesResponseType(typeof(CoveragePage<CoverageHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> History(Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return ToAction(await service.HistoryAsync(actor, id, page, pageSize, cancellationToken));
    }

    [HttpGet("candidates")]
    [ProducesResponseType(typeof(CoveragePage<CoveragePerson>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Candidates([FromQuery] string? purpose, [FromQuery] Guid? coveredAccountId,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50, CancellationToken cancellationToken = default)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        if (!TryEnum(purpose, out CandidatePurpose scope)) return BadRequest(new { message = "El propósito indicado no es válido." });
        return ToAction(await service.CandidatesAsync(actor, scope, coveredAccountId, page, pageSize, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CoverageDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateCoverageRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        var result = await service.CreateAsync(actor, request, cancellationToken);
        return result.Code == CoverageResultCode.Success && result.Value is not null
            ? CreatedAtAction(nameof(Get), new { id = result.Value.Id }, result.Value)
            : ToAction(result);
    }

    [HttpPatch("{id:guid}/dates")]
    [ProducesResponseType(typeof(CoverageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateDates(Guid id, [FromBody] UpdateCoverageDatesRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return ToAction(await service.UpdateDatesAsync(actor, id, request, cancellationToken));
    }

    [HttpPost("{id:guid}/revocations")]
    [ProducesResponseType(typeof(CoverageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Revoke(Guid id, [FromBody] RevokeCoverageRequest request, CancellationToken cancellationToken)
    {
        if (!TryActor(out var actor)) return Unauthorized();
        return ToAction(await service.RevokeAsync(actor, id, request, cancellationToken));
    }

    private bool TryActor(out Guid id) => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id);
    private static bool TryEnum<T>(string? value, out T result) where T : struct, Enum =>
        Enum.TryParse(value, true, out result) && Enum.IsDefined(result) &&
        string.Equals(value, result.ToString(), StringComparison.OrdinalIgnoreCase);

    private IActionResult ToAction<T>(CoverageResult<T> result) => result.Code switch
    {
        CoverageResultCode.Success => Ok(result.Value),
        CoverageResultCode.NotAuthorized => Forbid(),
        CoverageResultCode.NotFound => NotFound(),
        CoverageResultCode.Conflict => Conflict(new { message = result.Message ?? "La cobertura cambió. Actualiza e inténtalo de nuevo." }),
        _ => BadRequest(new { message = result.Message ?? "Revisa los datos proporcionados." }),
    };
}

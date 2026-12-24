using Hub.Business.ActivityTypes;
using Hub.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hub.Api.Controllers;

[ApiController]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
[Route("api/v1/activity-type-synchronizations")]
public sealed class ActivityTypeSynchronizationsController(SynchronizeActivityTypesService synchronization) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(ActivityTypeSyncResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Synchronize(CancellationToken cancellationToken) =>
        Ok(await synchronization.SynchronizeAsync(cancellationToken));
}

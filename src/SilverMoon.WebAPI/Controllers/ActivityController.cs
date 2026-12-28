using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Activity;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class ActivityController : ControllerBase
{
    private readonly IActivityService _activityService;

    public ActivityController(IActivityService activityService)
    {
        _activityService = activityService;
    }

    /// <summary>
    /// Returns one page of the project's history, newest first: who added, changed, deleted or brought back what, with the old and new values.
    /// </summary>
    /// <response code="200">History retrieved successfully</response>
    [HttpGet("projects/{projectId:guid}/activity")]
    public async Task<ActionResult<ActivityListResponse>> GetAsync(
        Guid projectId, [FromQuery] RecordType? recordType, [FromQuery] ActivityAction? action, CancellationToken cancellationToken,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        return Ok(await _activityService.GetAsync(projectId, recordType, action, page, pageSize, cancellationToken));
    }

    /// <summary>
    /// Brings deleted records back.
    /// </summary>
    /// <response code="200">Brought back; returns how many</response>
    /// <response code="400">Its place is taken (the number is used again, or the unit has a new deal) or what it belongs to is deleted</response>
    /// <response code="404">None of the records is deleted</response>
    [HttpPost("activity/restore")]
    public async Task<ActionResult<ChangeSummary>> RestoreAsync(RestoreRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _activityService.RestoreAsync(request, cancellationToken));
    }
}

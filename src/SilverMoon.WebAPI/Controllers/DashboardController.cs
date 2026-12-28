using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Route("projects/{projectId:guid}/dashboard")]
[Produces("application/json")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>
    /// Returns the project at a glance: sales, expenses and units in total, money in and out per month, and expenses per category.
    /// </summary>
    /// <response code="200">Overview retrieved successfully</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet]
    public async Task<ActionResult<DashboardResponse>> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _dashboardService.GetAsync(projectId, cancellationToken));
    }
}

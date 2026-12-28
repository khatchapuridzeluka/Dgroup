using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class BudgetController : ControllerBase
{
    private readonly IBudgetService _budgetService;

    public BudgetController(IBudgetService budgetService)
    {
        _budgetService = budgetService;
    }

    /// <summary>
    /// Returns the planned costs with what is already spent on each, and the totals.
    /// </summary>
    /// <response code="200">Budget retrieved successfully</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/budget")]
    public async Task<ActionResult<BudgetResponse>> GetAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _budgetService.GetAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Adds a planned cost.
    /// </summary>
    /// <response code="201">Planned cost added</response>
    /// <response code="400">The name or the amount is missing, or a value is not valid</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/budget-items")]
    [ProducesResponseType(typeof(BudgetItemResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<BudgetItemResponse>> AddAsync(
        Guid projectId, BudgetItemRequest request, CancellationToken cancellationToken)
    {
        var added = await _budgetService.AddAsync(projectId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Changes a planned cost.
    /// </summary>
    /// <response code="200">Planned cost updated</response>
    /// <response code="400">The name or the amount is missing, or a value is not valid</response>
    /// <response code="404">No planned cost with this ID, or it is deleted</response>
    [HttpPut("budget-items/{id:guid}")]
    public async Task<ActionResult<BudgetItemResponse>> UpdateAsync(Guid id, BudgetItemRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _budgetService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a planned cost (it is only marked deleted and can be brought back).
    /// </summary>
    /// <response code="204">Planned cost deleted</response>
    /// <response code="404">No planned cost with this ID, or it is already deleted</response>
    [HttpDelete("budget-items/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _budgetService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

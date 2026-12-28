using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class CalculationsController : ControllerBase
{
    private readonly ICalculationService _calculationService;

    public CalculationsController(ICalculationService calculationService)
    {
        _calculationService = calculationService;
    }

    /// <summary>
    /// Returns the project's calculations with their lines and totals, in order.
    /// </summary>
    /// <response code="200">Calculations retrieved successfully; empty when there are none</response>
    [HttpGet("projects/{projectId:guid}/calculations")]
    public async Task<ActionResult<IReadOnlyList<CalculationResponse>>> GetAllAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _calculationService.GetAllAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Adds a calculation.
    /// </summary>
    /// <response code="201">Calculation added</response>
    /// <response code="400">A name is missing or there are too many lines</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/calculations")]
    [ProducesResponseType(typeof(CalculationResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CalculationResponse>> AddAsync(
        Guid projectId, CalculationRequest request, CancellationToken cancellationToken)
    {
        var added = await _calculationService.AddAsync(projectId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Changes a calculation; the given lines replace the earlier ones.
    /// </summary>
    /// <response code="200">Calculation updated</response>
    /// <response code="400">A name is missing or there are too many lines</response>
    /// <response code="404">No calculation with this ID, or it is deleted</response>
    [HttpPut("calculations/{id:guid}")]
    public async Task<ActionResult<CalculationResponse>> UpdateAsync(Guid id, CalculationRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _calculationService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a calculation (it is only marked deleted and can be brought back).
    /// </summary>
    /// <response code="204">Calculation deleted</response>
    /// <response code="404">No calculation with this ID, or it is already deleted</response>
    [HttpDelete("calculations/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _calculationService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}

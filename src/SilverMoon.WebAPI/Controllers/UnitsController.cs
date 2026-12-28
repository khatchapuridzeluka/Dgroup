using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Sales;
using Microsoft.AspNetCore.Mvc;

namespace SilverMoon.WebAPI.Controllers;

[ApiController]
[Produces("application/json")]
public class UnitsController : ControllerBase
{
    private readonly IUnitService _unitService;

    public UnitsController(IUnitService unitService)
    {
        _unitService = unitService;
    }

    /// <summary>
    /// Returns the project's apartments, commercial spaces and parking spots with their status, price and buyer, and totals per type and floor.
    /// </summary>
    /// <response code="200">Units retrieved successfully</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/units")]
    public async Task<ActionResult<UnitListResponse>> GetAllAsync(Guid projectId, CancellationToken cancellationToken)
    {
        return Ok(await _unitService.GetAllAsync(projectId, cancellationToken));
    }

    /// <summary>
    /// Returns the units of one type by price, floor and size, and what they brought and still can bring.
    /// </summary>
    /// <response code="200">Analytics retrieved successfully; empty lists when there are no such units</response>
    /// <response code="404">No project with this ID</response>
    [HttpGet("projects/{projectId:guid}/units/analytics")]
    public async Task<ActionResult<UnitAnalyticsResponse>> GetAnalyticsAsync(
        Guid projectId, [FromQuery] UnitType type, CancellationToken cancellationToken)
    {
        return Ok(await _unitService.GetAnalyticsAsync(projectId, type, cancellationToken));
    }

    /// <summary>
    /// Adds a unit.
    /// </summary>
    /// <response code="201">Unit added</response>
    /// <response code="400">The number is already used for this type, or a value is not valid</response>
    /// <response code="404">No project with this ID</response>
    [HttpPost("projects/{projectId:guid}/units")]
    [ProducesResponseType(typeof(UnitResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<UnitResponse>> AddAsync(Guid projectId, UnitRequest request, CancellationToken cancellationToken)
    {
        var added = await _unitService.AddAsync(projectId, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, added);
    }

    /// <summary>
    /// Sets the list price of the free units of one type, or of one floor, from a price per square metre; with preview it only shows the result.
    /// </summary>
    /// <response code="200">Returns how many units changed (or would change) and their value before and after</response>
    /// <response code="400">The price is not above 0</response>
    [HttpPost("projects/{projectId:guid}/units/reprice")]
    public async Task<ActionResult<RepriceResponse>> RepriceAsync(
        Guid projectId, RepriceRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _unitService.RepriceAsync(projectId, request, cancellationToken));
    }

    /// <summary>
    /// Changes a unit.
    /// </summary>
    /// <response code="200">Unit updated</response>
    /// <response code="400">The number is already used for this type, or a value is not valid</response>
    /// <response code="404">No unit with this ID, or it is deleted</response>
    [HttpPut("units/{id:guid}")]
    public async Task<ActionResult<UnitResponse>> UpdateAsync(Guid id, UnitRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _unitService.UpdateAsync(id, request, cancellationToken));
    }

    /// <summary>
    /// Deletes a unit that has no deal (it is only marked deleted and can be brought back).
    /// </summary>
    /// <response code="204">Unit deleted</response>
    /// <response code="400">The unit has a deal</response>
    /// <response code="404">No unit with this ID, or it is already deleted</response>
    [HttpDelete("units/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        await _unitService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
